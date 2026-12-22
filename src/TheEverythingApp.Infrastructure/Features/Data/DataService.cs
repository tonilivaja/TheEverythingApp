using Microsoft.EntityFrameworkCore;
using TheEverythingApp.Application.Features.Data;
using TheEverythingApp.Application.Features.Habits;
using TheEverythingApp.Application.Features.Todos;
using TheEverythingApp.Contracts.Features.Data;
using TheEverythingApp.Contracts.Features.Habits;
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
			.OrderBy(h => h.SortOrder)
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
					.ToList()))
				.ToList(),
			todos);
	}

	public async Task<ImportResult> ImportAsync(ImportRequest request)
	{
		await using var transaction = await _context.Database.BeginTransactionAsync();

		var habits = await _context.Habits.ToListAsync();
		var nextSortOrder = habits.Count == 0 ? 0 : habits.Max(h => h.SortOrder) + 1;
		int habitsCreated = 0, created = 0, replaced = 0, skipped = 0;
		var otherType = new List<string>();

		foreach (var source in request.Data.Habits)
		{
			var quantified = source.TrackingType == TrackingType.Quantified;
			var habit = habits.FirstOrDefault(h => string.Equals(h.Name, source.Name.Trim(), StringComparison.OrdinalIgnoreCase));

			if (habit is null)
			{
				// A habit that does not exist is created as defined in the file, at the end of the list.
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
					UsesLabels = !quantified && source.UsesLabels,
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

		await _context.SaveChangesAsync();
		await transaction.CommitAsync();

		return new ImportResult(habitsCreated, created, replaced, skipped, otherType, todosCreated, todosReplaced, todosSkipped);
	}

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
