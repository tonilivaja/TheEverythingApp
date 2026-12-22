using System.Globalization;
using Microsoft.EntityFrameworkCore;
using TheEverythingApp.Application.Features.Habits;
using TheEverythingApp.Contracts.Features.Habits;
using TheEverythingApp.Infrastructure.Persistence;

namespace TheEverythingApp.Infrastructure.Features.Habits;

public class HabitService : IHabitService
{
	private readonly AppDbContext _context;

	public HabitService(AppDbContext context)
	{
		_context = context;
	}

	// ── CRUD ─────────────────────────────────────────────────────────────────

	public async Task<IEnumerable<HabitResponse>> GetAllAsync(bool includeInactive = false)
	{
		var query = _context.Habits.AsNoTracking();

		if (!includeInactive)
			query = query.Where(h => h.IsActive);

		var habits = await query
			.OrderBy(h => h.SortOrder)
			.ThenBy(h => h.Name)
			.ToListAsync();

		return habits.Select(ToResponse);
	}

	public async Task<HabitResponse?> GetByIdAsync(int id)
	{
		var habit = await _context.Habits
			.AsNoTracking()
			.SingleOrDefaultAsync(h => h.Id == id);

		return habit is null ? null : ToResponse(habit);
	}

	public async Task<HabitResponse> CreateAsync(CreateHabitRequest request)
	{
		var quantified = request.TrackingType == TrackingType.Quantified;

		var habit = new Habit
		{
			Name = request.Name,
			Description = request.Description,
			TrackingType = request.TrackingType,
			TargetValue = quantified ? request.TargetValue : null,
			TargetUnit = quantified ? request.TargetUnit : null,
			GoalDirection = request.GoalDirection,
			WeeklyGoalDays = quantified ? null : request.WeeklyGoalDays,
			UsesLabels = !quantified && request.UsesLabels,
			// A new habit goes to the end of the list.
			SortOrder = (await _context.Habits.MaxAsync(h => (int?)h.SortOrder) ?? -1) + 1
		};

		_context.Habits.Add(habit);
		await _context.SaveChangesAsync();

		return ToResponse(habit);
	}

	public async Task<HabitResponse?> UpdateAsync(int id, UpdateHabitRequest request)
	{
		var habit = await _context.Habits.SingleOrDefaultAsync(h => h.Id == id);

		if (habit is null)
			return null;

		var quantified = habit.TrackingType == TrackingType.Quantified;

		habit.Name = request.Name;
		habit.Description = request.Description;
		habit.TargetValue = quantified ? request.TargetValue : null;
		habit.TargetUnit = quantified ? request.TargetUnit : null;
		habit.IsActive = request.IsActive;
		habit.GoalDirection = request.GoalDirection;
		habit.WeeklyGoalDays = quantified ? null : request.WeeklyGoalDays;
		habit.UsesLabels = !quantified && request.UsesLabels;

		await _context.SaveChangesAsync();

		return ToResponse(habit);
	}

	public async Task ReorderAsync(IReadOnlyList<int> habitIds)
	{
		var habits = await _context.Habits
			.OrderBy(h => h.SortOrder)
			.ThenBy(h => h.Name)
			.ToListAsync();

		// The listed habits first, in the given order (unknown ids are ignored), then the others in their current order.
		var position = habitIds.Distinct().Select((id, index) => (id, index)).ToDictionary(x => x.id, x => x.index);
		var ordered = habits
			.OrderBy(h => position.TryGetValue(h.Id, out var index) ? index : int.MaxValue)
			.ToList();

		for (var i = 0; i < ordered.Count; i++)
			ordered[i].SortOrder = i;

		await _context.SaveChangesAsync();
	}

	public async Task<bool> DeleteAsync(int id)
	{
		var habit = await _context.Habits.SingleOrDefaultAsync(h => h.Id == id);

		if (habit is null)
			return false;

		_context.Habits.Remove(habit);
		await _context.SaveChangesAsync();

		return true;
	}

	// ── ENTRIES ───────────────────────────────────────────────────────────────

	public async Task<HabitEntryResponse?> LogEntryAsync(int habitId, LogEntryRequest request)
	{
		var habit = await _context.Habits
			.AsNoTracking()
			.SingleOrDefaultAsync(h => h.Id == habitId);
		if (habit is null)
			return null;

		var alreadyLogged = await _context.HabitEntries
			.AnyAsync(e => e.HabitId == habitId && e.CompletedAt == request.CompletedAt);

		if (alreadyLogged)
			throw new InvalidOperationException(
				$"An entry for {request.CompletedAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)} already exists.");

		var isDone = habit.TrackingType == TrackingType.Quantified || request.IsDone;

		var entry = new HabitEntry
		{
			HabitId = habitId,
			CompletedAt = request.CompletedAt,
			ActualValue = request.ActualValue,
			Notes = request.Notes,
			Labels = habit.UsesLabels && isDone ? NormalizeLabels(request.Labels) : [],
			IsDone = isDone
		};

		_context.HabitEntries.Add(entry);
		await _context.SaveChangesAsync();

		return ToEntryResponse(entry);
	}

	public async Task<HabitEntryResponse?> UpdateEntryAsync(int habitId, int entryId, UpdateEntryRequest request)
	{
		var entry = await _context.HabitEntries
			.Include(e => e.Habit)
			.SingleOrDefaultAsync(e => e.Id == entryId && e.HabitId == habitId);

		if (entry is null)
			return null;

		var isDone = entry.Habit.TrackingType == TrackingType.Quantified || request.IsDone;

		entry.ActualValue = request.ActualValue;
		entry.Notes = request.Notes;
		entry.Labels = entry.Habit.UsesLabels && isDone ? NormalizeLabels(request.Labels) : [];
		entry.IsDone = isDone;

		await _context.SaveChangesAsync();

		return ToEntryResponse(entry);
	}

	public async Task<bool> DeleteEntryAsync(int habitId, int entryId)
	{
		var entry = await _context.HabitEntries
			.SingleOrDefaultAsync(e => e.Id == entryId && e.HabitId == habitId);

		if (entry is null)
			return false;

		_context.HabitEntries.Remove(entry);
		await _context.SaveChangesAsync();

		return true;
	}

	public async Task<IEnumerable<HabitEntryResponse>> GetEntriesAsync(
		int habitId, DateOnly? from = null, DateOnly? to = null)
	{
		var query = _context.HabitEntries
			.AsNoTracking()
			.Where(e => e.HabitId == habitId);

		if (from.HasValue)
			query = query.Where(e => e.CompletedAt >= from.Value);

		if (to.HasValue)
			query = query.Where(e => e.CompletedAt <= to.Value);

		var entries = await query
			.OrderByDescending(e => e.CompletedAt)
			.ToListAsync();

		return entries.Select(ToEntryResponse);
	}

	public async Task<IEnumerable<HabitEntryResponse>> GetAllEntriesAsync(DateOnly from, DateOnly to)
	{
		var entries = await _context.HabitEntries
			.AsNoTracking()
			.Where(e => e.CompletedAt >= from && e.CompletedAt <= to)
			.OrderBy(e => e.CompletedAt)
			.ThenBy(e => e.HabitId)
			.ToListAsync();

		return entries.Select(ToEntryResponse);
	}

	public async Task<IEnumerable<string>?> GetLabelsAsync(int habitId)
	{
		var exists = await _context.Habits.AnyAsync(h => h.Id == habitId);
		if (!exists)
			return null;

		var labelLists = await _context.HabitEntries
			.AsNoTracking()
			.Where(e => e.HabitId == habitId)
			.Select(e => e.Labels)
			.ToListAsync();

		return labelLists
			.SelectMany(labels => labels)
			.GroupBy(label => label, StringComparer.OrdinalIgnoreCase)
			.OrderByDescending(group => group.Count())
			.ThenBy(group => group.Key, StringComparer.OrdinalIgnoreCase)
			.Select(group => group.First());
	}

	// ── STATISTICS ────────────────────────────────────────────────────────────

	public async Task<HabitStatsResponse?> GetStatsAsync(int habitId, DateOnly? today = null)
	{
		var habit = await _context.Habits
			.AsNoTracking()
			.SingleOrDefaultAsync(h => h.Id == habitId);

		if (habit is null)
			return null;

		var referenceDate = today ?? DateOnly.FromDateTime(DateTime.UtcNow);

		var entries = await _context.HabitEntries
			.AsNoTracking()
			.Where(e => e.HabitId == habitId)
			.ToListAsync();

		return BuildStats(habit, entries, referenceDate);
	}

	public async Task<IEnumerable<HabitStatsResponse>> GetAllStatsAsync(bool includeInactive = false, DateOnly? today = null)
	{
		var referenceDate = today ?? DateOnly.FromDateTime(DateTime.UtcNow);

		var query = _context.Habits.AsNoTracking();

		if (!includeInactive)
			query = query.Where(h => h.IsActive);

		var habits = await query
			.OrderBy(h => h.SortOrder)
			.ThenBy(h => h.Name)
			.ToListAsync();

		var habitIds = habits.Select(h => h.Id).ToList();

		// Single user, at most a few thousand entries: all of them are loaded and evaluated in memory.
		var entriesByHabit = (await _context.HabitEntries
			.AsNoTracking()
			.Where(e => habitIds.Contains(e.HabitId))
			.ToListAsync())
			.ToLookup(e => e.HabitId);

		return habits.Select(h => BuildStats(h, entriesByHabit[h.Id].ToList(), referenceDate));
	}

	// ── HELPERS ───────────────────────────────────────────────────────────────

	private const int RecentWeekCount = 12;

	private static HabitStatsResponse BuildStats(Habit habit, IReadOnlyList<HabitEntry> entries, DateOnly today)
	{
		var byDate = entries.ToDictionary(e => e.CompletedAt);
		var todayEntry = byDate.GetValueOrDefault(today);

		// The habit starts on the day it was created, or on its first entry if that is earlier (imported entries).
		var start = DateOnly.FromDateTime(habit.CreatedAt);
		if (entries.Count > 0 && entries.Min(e => e.CompletedAt) < start)
			start = entries.Min(e => e.CompletedAt);

		var weeks = EvaluateWeeks(habit, byDate, start, today);

		return new HabitStatsResponse(
			HabitId: habit.Id,
			HabitName: habit.Name,
			TotalCompletions: entries.Count(e => e.IsDone),
			CurrentWeekStreak: CurrentWeekStreak(weeks),
			LongestWeekStreak: LongestWeekStreak(weeks),
			RecentWeeksOnTrack: weeks.Where(w => w.Finished).TakeLast(RecentWeekCount).Count(w => w.Result == WeekResult.OnTrack),
			RecentWeeks: weeks.Where(w => w.Finished).TakeLast(RecentWeekCount).Count(),
			GoalRateLast7Days: GoalRate(habit, byDate, start, today, 7),
			GoalRateLast30Days: GoalRate(habit, byDate, start, today, 30),
			CompletedToday: todayEntry is { IsDone: true },
			TodayEntry: todayEntry is null ? null : ToEntryResponse(todayEntry));
	}

	// The results of all weeks from the week of the start to the current week, oldest first.
	// Empty when the habit has no goal.
	private static List<WeekOutcome> EvaluateWeeks(Habit habit, Dictionary<DateOnly, HabitEntry> byDate, DateOnly start, DateOnly today)
	{
		var hasGoal = habit.TrackingType == TrackingType.Quantified ? habit.TargetValue.HasValue : habit.WeeklyGoalDays.HasValue;
		if (!hasGoal || start > today)
			return [];

		var weeks = new List<WeekOutcome>();
		for (var monday = HabitWeek.MondayOf(start); monday <= today; monday = monday.AddDays(7))
		{
			var weekEntries = Enumerable.Range(0, 7)
				.Select(i => byDate.GetValueOrDefault(monday.AddDays(i)))
				.OfType<HabitEntry>()
				.Select(e => new WeekEntry(e.IsDone, e.ActualValue))
				.ToList();
			weeks.Add(HabitWeek.Evaluate(habit.TrackingType, habit.GoalDirection, habit.WeeklyGoalDays, habit.TargetValue,
				weekEntries, monday, today));
		}
		return weeks;
	}

	// Finished weeks on track in a row, counted back from the last finished week. The current week adds one
	// when it is already on track, and makes the streak 0 when it is already missed.
	private static int CurrentWeekStreak(List<WeekOutcome> weeks)
	{
		if (weeks.Count == 0)
			return 0;

		var current = weeks[^1].Finished ? null : weeks[^1];
		if (current?.Result == WeekResult.Missed)
			return 0;

		var streak = current?.Result == WeekResult.OnTrack ? 1 : 0;
		for (var i = weeks.Count - (current is null ? 1 : 2); i >= 0 && weeks[i].Result == WeekResult.OnTrack; i--)
			streak++;
		return streak;
	}

	private static int LongestWeekStreak(List<WeekOutcome> weeks)
	{
		int longest = 0, run = 0;
		foreach (var week in weeks)
		{
			run = week.Result == WeekResult.OnTrack ? run + 1 : 0;
			longest = Math.Max(longest, run);
		}
		return longest;
	}

	// Share of the last `days` days (today included) that met the day's part of the goal. Days before the habit
	// started are not counted, and today only once it has an entry.
	private static double GoalRate(Habit habit, Dictionary<DateOnly, HabitEntry> byDate, DateOnly start, DateOnly today, int days)
	{
		int counted = 0, met = 0;
		for (var i = 0; i < days; i++)
		{
			var date = today.AddDays(-i);
			if (date < start)
				break;

			var entry = byDate.GetValueOrDefault(date);
			if (date == today && entry is null)
				continue;

			counted++;
			if (entry is not null && MeetsDayGoal(habit, entry))
				met++;
		}
		return counted == 0 ? 0 : Math.Round((double)met / counted * 100, 1);
	}

	// Quantified: a value within the target (any value without a target). Binary "at most N days": the day is
	// marked not done. Other Binary habits: the day is marked done.
	private static bool MeetsDayGoal(Habit habit, HabitEntry entry)
	{
		var atMost = habit.GoalDirection == GoalDirection.AtMost;

		if (habit.TrackingType == TrackingType.Quantified)
		{
			if (entry.ActualValue is not { } value)
				return false;
			return habit.TargetValue is not { } target || (atMost ? value <= target : value >= target);
		}

		return atMost && habit.WeeklyGoalDays.HasValue ? !entry.IsDone : entry.IsDone;
	}

	// Trims the labels, drops empty ones and removes duplicates that differ only in case.
	private static List<string> NormalizeLabels(IEnumerable<string>? labels) =>
		(labels ?? [])
			.Select(label => label.Trim())
			.Where(label => label.Length > 0)
			.Distinct(StringComparer.OrdinalIgnoreCase)
			.ToList();

	private static HabitResponse ToResponse(Habit h) => new(
		h.Id, h.Name, h.Description, h.TrackingType,
		h.TargetValue, h.TargetUnit, h.IsActive, h.CreatedAt,
		h.GoalDirection, h.WeeklyGoalDays, h.UsesLabels, h.SortOrder);

	private static HabitEntryResponse ToEntryResponse(HabitEntry e) => new(
		e.Id, e.HabitId, e.CompletedAt, e.ActualValue, e.Notes, e.Labels, e.IsDone);
}
