using Microsoft.EntityFrameworkCore;
using TheEverythingApp.Application.Features.Data;
using TheEverythingApp.Application.Features.Habits;
using TheEverythingApp.Application.Features.Todos;
using TheEverythingApp.Application.Features.Workouts;
using TheEverythingApp.Contracts.Features.Data;
using TheEverythingApp.Contracts.Features.Habits;
using TheEverythingApp.Contracts.Features.Workouts;
using TheEverythingApp.Infrastructure.Persistence;

namespace TheEverythingApp.Infrastructure.Features.Data;

public class DataService : IDataService
{
	private readonly AppDbContext _context;

	public DataService(AppDbContext context)
	{
		_context = context;
	}

	public async Task<DataExport> ExportAsync(DateOnly? from, DateOnly? to)
	{
		var habits = await _context.Habits
			.AsNoTracking()
			.OrderByDescending(h => h.LinkedToWorkouts)
			.ThenBy(h => h.SortOrder)
			.ThenBy(h => h.Name)
			.ToListAsync();

		var entries = (await _context.HabitEntries
			.AsNoTracking()
			.Where(e => (from == null || e.CompletedAt >= from) && (to == null || e.CompletedAt <= to))
			.OrderBy(e => e.CompletedAt)
			.ToListAsync())
			.ToLookup(e => e.HabitId);

		var todos = await _context.TodoItems
			.AsNoTracking()
			.OrderBy(t => t.CreatedAt)
			.Select(t => new ExportTodo(t.Title, t.Notes, t.Priority, t.DueDate, t.IsCompleted, t.CompletedAt, t.ArchivedAt, t.CreatedAt))
			.ToListAsync();

		var workoutTypes = await _context.WorkoutTypes
			.AsNoTracking()
			.OrderBy(t => t.Name)
			.ToListAsync();

		var workouts = await _context.Workouts
			.AsNoTracking()
			.Include(w => w.WorkoutType)
			.Where(w => (from == null || w.Date >= from) && (to == null || w.Date <= to))
			.OrderBy(w => w.Date)
			.ThenBy(w => w.CreatedAt)
			.ToListAsync();

		return new DataExport(
			DataExport.CurrentFormatVersion,
			DateTime.UtcNow,
			from,
			to,
			habits.Select(h => new ExportHabit(
				h.Name, h.Description, h.TrackingType, h.TargetValue, h.TargetUnit, h.IsActive, h.CreatedAt,
				h.GoalDirection, h.WeeklyGoalDays, h.UsesLabels,
				entries[h.Id]
					.Select(e => new ExportEntry(e.CompletedAt, e.ActualValue, e.Notes, e.Labels.Count > 0 ? e.Labels : null, e.IsDone))
					.ToList(),
				h.LinkedToWorkouts))
				.ToList(),
			todos,
			workoutTypes
				.Select(t => new ExportWorkoutType(t.Name, t.Kind, t.MuscleGroups.Select(m => m.ToString()).ToList(), t.IsActive, t.CreatedAt))
				.ToList(),
			workouts
				.Select(w => new ExportWorkout(w.Date, w.WorkoutType.Name, w.DurationMinutes, w.Notes, w.CreatedAt))
				.ToList());
	}

	public async Task<ImportResult> ImportAsync(ImportRequest request)
	{
		await using var transaction = await _context.Database.BeginTransactionAsync();

		var habits = await _context.Habits.ToListAsync();
		var nextSortOrder = habits.Count == 0 ? 0 : habits.Max(h => h.SortOrder) + 1;
		var hasLinkedHabit = habits.Any(h => h.LinkedToWorkouts);
		int habitsCreated = 0, created = 0, replaced = 0, skipped = 0;
		var otherType = new List<string>();

		foreach (var source in request.Data.Habits)
		{
			var quantified = source.TrackingType == TrackingType.Quantified;
			var habit = habits.FirstOrDefault(h => string.Equals(h.Name, source.Name.Trim(), StringComparison.OrdinalIgnoreCase));

			if (habit is null)
			{
				// A habit that does not exist is created as defined in the file, at the end of the list. Only one habit
				// can be linked to workouts; when the app already has one, the habit is created without the link.
				var linked = !quantified && source.LinkedToWorkouts && !hasLinkedHabit;
				hasLinkedHabit |= linked;
				habit = new Habit
				{
					Name = source.Name.Trim(),
					Description = source.Description,
					TrackingType = source.TrackingType,
					TargetValue = quantified ? source.TargetValue : null,
					TargetUnit = quantified ? source.TargetUnit : null,
					IsActive = source.IsActive,
					CreatedAt = DateTime.SpecifyKind(source.CreatedAt, DateTimeKind.Utc),
					GoalDirection = source.GoalDirection,
					WeeklyGoalDays = quantified ? null : source.WeeklyGoalDays,
					UsesLabels = !quantified && !linked && source.UsesLabels,
					LinkedToWorkouts = linked,
					SortOrder = nextSortOrder++
				};
				_context.Habits.Add(habit);
				habits.Add(habit);
				habitsCreated++;
			}
			else if (habit.TrackingType != source.TrackingType)
			{
				// An existing habit keeps its settings; entries of another tracking type would not fit it.
				otherType.Add(source.Name);
				continue;
			}

			// The habit linked to workouts has no entries of its own.
			if (habit.LinkedToWorkouts)
				continue;

			var sourceEntries = source.Entries
				.Where(e => (request.From == null || e.Date >= request.From) && (request.To == null || e.Date <= request.To))
				.GroupBy(e => e.Date)
				.Select(group => group.Last())
				.ToList();
			if (sourceEntries.Count == 0)
				continue;

			// A new habit has Id 0 here and no entries in the database yet.
			var dates = sourceEntries.Select(e => e.Date).ToList();
			var existing = habit.Id == 0
				? []
				: await _context.HabitEntries
					.Where(e => e.HabitId == habit.Id && dates.Contains(e.CompletedAt))
					.ToDictionaryAsync(e => e.CompletedAt);

			foreach (var sourceEntry in sourceEntries)
			{
				// The same rules as logging an entry in the app.
				var isDone = quantified || sourceEntry.IsDone;
				var labels = habit.UsesLabels && isDone ? NormalizeLabels(sourceEntry.Labels) : [];

				if (existing.TryGetValue(sourceEntry.Date, out var entry))
				{
					if (!request.ReplaceExisting)
					{
						skipped++;
						continue;
					}
					replaced++;
				}
				else
				{
					entry = new HabitEntry { Habit = habit, CompletedAt = sourceEntry.Date };
					_context.HabitEntries.Add(entry);
					created++;
				}

				entry.ActualValue = quantified ? sourceEntry.ActualValue : null;
				entry.Notes = sourceEntry.Notes;
				entry.Labels = labels;
				entry.IsDone = isDone;
			}
		}

		var (todosCreated, todosReplaced, todosSkipped) = await ImportTodosAsync(request.Data.Todos ?? [], request.ReplaceExisting);
		var (typesCreated, workoutsCreated, workoutsReplaced, workoutsSkipped) = await ImportWorkoutsAsync(request);

		await _context.SaveChangesAsync();
		await transaction.CommitAsync();

		return new ImportResult(habitsCreated, created, replaced, skipped, otherType, todosCreated, todosReplaced, todosSkipped,
			typesCreated, workoutsCreated, workoutsReplaced, workoutsSkipped);
	}

	// Workout types are matched by name, ignoring case; a type that does not exist is created as in the file, and an
	// existing type keeps its settings. A workout is the same as an existing one when the type, the date and the
	// creation time are the same.
	private async Task<(int TypesCreated, int Created, int Replaced, int Skipped)> ImportWorkoutsAsync(ImportRequest request)
	{
		var types = await _context.WorkoutTypes.ToListAsync();
		int typesCreated = 0, created = 0, replaced = 0, skipped = 0;

		foreach (var source in request.Data.WorkoutTypes ?? [])
		{
			if (FindType(types, source.Name) is not null)
				continue;

			var type = new WorkoutType
			{
				Name = source.Name.Trim(),
				Kind = source.Kind,
				MuscleGroups = source.MuscleGroups
					.Select(name => Enum.TryParse<MuscleGroup>(name, ignoreCase: true, out var muscle) ? muscle : (MuscleGroup?)null)
					.OfType<MuscleGroup>()
					.Distinct()
					.Order()
					.ToList(),
				IsActive = source.IsActive,
				CreatedAt = ToUtc(source.CreatedAt)
			};
			_context.WorkoutTypes.Add(type);
			types.Add(type);
			typesCreated++;
		}

		var existing = await _context.Workouts.ToListAsync();
		var sourceWorkouts = (request.Data.Workouts ?? [])
			.Where(w => (request.From == null || w.Date >= request.From) && (request.To == null || w.Date <= request.To));

		foreach (var source in sourceWorkouts)
		{
			var type = FindType(types, source.WorkoutType);
			if (type is null)
			{
				skipped++;
				continue;
			}

			var createdAt = ToUtc(source.CreatedAt);
			// A new type has Id 0 until it is saved, so it is compared as an object.
			var workout = existing.FirstOrDefault(w =>
				(w.WorkoutType == type || (type.Id != 0 && w.WorkoutTypeId == type.Id)) && w.Date == source.Date && w.CreatedAt == createdAt);

			if (workout is not null)
			{
				if (!request.ReplaceExisting)
				{
					skipped++;
					continue;
				}
				replaced++;
			}
			else
			{
				workout = new Workout { WorkoutType = type, Date = source.Date, CreatedAt = createdAt };
				_context.Workouts.Add(workout);
				existing.Add(workout);
				created++;
			}

			workout.DurationMinutes = source.DurationMinutes;
			workout.Notes = string.IsNullOrWhiteSpace(source.Notes) ? null : source.Notes.Trim();
		}

		return (typesCreated, created, replaced, skipped);
	}

	private static WorkoutType? FindType(List<WorkoutType> types, string name) =>
		types.FirstOrDefault(t => string.Equals(t.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));

	// A to-do in the file is the same as an existing one when the title and the creation time are the same,
	// so importing the same file twice does not add it twice.
	private async Task<(int Created, int Replaced, int Skipped)> ImportTodosAsync(List<ExportTodo> source, bool replaceExisting)
	{
		var existing = await _context.TodoItems.ToListAsync();
		int created = 0, replaced = 0, skipped = 0;

		foreach (var item in source)
		{
			var title = item.Title.Trim();
			var createdAt = ToUtc(item.CreatedAt);
			var todo = existing.FirstOrDefault(t => t.Title == title && t.CreatedAt == createdAt);

			if (todo is not null)
			{
				if (!replaceExisting)
				{
					skipped++;
					continue;
				}
				replaced++;
			}
			else
			{
				todo = new TodoItem { CreatedAt = createdAt };
				_context.TodoItems.Add(todo);
				existing.Add(todo);
				created++;
			}

			todo.Title = title;
			todo.Notes = string.IsNullOrWhiteSpace(item.Notes) ? null : item.Notes.Trim();
			todo.Priority = item.Priority;
			todo.DueDate = item.DueDate;
			// The same rule as completing a to-do in the app: a completion time only while it is completed.
			todo.IsCompleted = item.IsCompleted;
			todo.CompletedAt = item.IsCompleted ? ToUtc(item.CompletedAt ?? createdAt) : null;
			todo.ArchivedAt = item.ArchivedAt is { } archivedAt ? ToUtc(archivedAt) : null;
		}

		return (created, replaced, skipped);
	}

	private static DateTime ToUtc(DateTime value) =>
		value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : DateTime.SpecifyKind(value, DateTimeKind.Utc);

	private static List<string> NormalizeLabels(IEnumerable<string>? labels) =>
		(labels ?? [])
			.Select(label => label.Trim())
			.Where(label => label.Length > 0)
			.Distinct(StringComparer.OrdinalIgnoreCase)
			.ToList();
}
