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
			.OrderBy(h => h.Name)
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
			UsesLabels = !quantified && request.UsesLabels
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

		var allDates = await _context.HabitEntries
			.AsNoTracking()
			.Where(e => e.HabitId == habitId && e.IsDone)
			.Select(e => e.CompletedAt)
			.ToListAsync();

		var todayEntry = await _context.HabitEntries
			.AsNoTracking()
			.SingleOrDefaultAsync(e => e.HabitId == habitId && e.CompletedAt == referenceDate);

		return BuildStats(habit, allDates, todayEntry, referenceDate);
	}

	public async Task<IEnumerable<HabitStatsResponse>> GetAllStatsAsync(bool includeInactive = false, DateOnly? today = null)
	{
		var referenceDate = today ?? DateOnly.FromDateTime(DateTime.UtcNow);

		var query = _context.Habits.AsNoTracking();

		if (!includeInactive)
			query = query.Where(h => h.IsActive);

		var habits = await query
			.OrderBy(h => h.Name)
			.ToListAsync();

		var habitIds = habits.Select(h => h.Id).ToList();

		var datesByHabit = (await _context.HabitEntries
			.AsNoTracking()
			.Where(e => habitIds.Contains(e.HabitId) && e.IsDone)
			.Select(e => new { e.HabitId, e.CompletedAt })
			.ToListAsync())
			.ToLookup(e => e.HabitId, e => e.CompletedAt);

		var todayEntries = await _context.HabitEntries
			.AsNoTracking()
			.Where(e => habitIds.Contains(e.HabitId) && e.CompletedAt == referenceDate)
			.ToDictionaryAsync(e => e.HabitId);

		return habits.Select(h => BuildStats(
			h,
			datesByHabit[h.Id].ToList(),
			todayEntries.GetValueOrDefault(h.Id),
			referenceDate));
	}

	// ── HELPERS ───────────────────────────────────────────────────────────────

	// allDates: the dates of the done entries. todayEntry: today's entry, done or not done.
	private static HabitStatsResponse BuildStats(
		Habit habit, IList<DateOnly> allDates, HabitEntry? todayEntry, DateOnly referenceDate)
	{
		var dateSet = new HashSet<DateOnly>(allDates);

		return new HabitStatsResponse(
			HabitId: habit.Id,
			HabitName: habit.Name,
			TotalCompletions: allDates.Count,
			CurrentStreak: CalculateCurrentStreak(dateSet, referenceDate),
			LongestStreak: CalculateLongestStreak(allDates),
			CompletionRateLast7Days: CalculateCompletionRate(dateSet, referenceDate, 7),
			CompletionRateLast30Days: CalculateCompletionRate(dateSet, referenceDate, 30),
			CompletedToday: todayEntry is { IsDone: true },
			TodayEntry: todayEntry is null ? null : ToEntryResponse(todayEntry));
	}

	private static int CalculateCurrentStreak(HashSet<DateOnly> dates, DateOnly today)
	{
		// Start from today if logged, otherwise from yesterday
		var cursor = dates.Contains(today) ? today : today.AddDays(-1);

		if (!dates.Contains(cursor))
			return 0;

		int streak = 0;
		while (dates.Contains(cursor))
		{
			streak++;
			cursor = cursor.AddDays(-1);
		}
		return streak;
	}

	private static int CalculateLongestStreak(IList<DateOnly> dates)
	{
		if (dates.Count == 0) return 0;

		var sorted = dates.OrderBy(d => d).ToList();
		int longest = 1;
		int current = 1;

		for (int i = 1; i < sorted.Count; i++)
		{
			if (sorted[i] == sorted[i - 1].AddDays(1))
			{
				current++;
				if (current > longest)
					longest = current;
			}
			else
			{
				current = 1;
			}
		}

		return longest;
	}

	private static double CalculateCompletionRate(HashSet<DateOnly> dates, DateOnly today, int days)
	{
		int count = 0;
		for (int i = 0; i < days; i++)
		{
			if (dates.Contains(today.AddDays(-i)))
				count++;
		}
		return Math.Round((double)count / days * 100, 1);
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
		h.GoalDirection, h.WeeklyGoalDays, h.UsesLabels);

	private static HabitEntryResponse ToEntryResponse(HabitEntry e) => new(
		e.Id, e.HabitId, e.CompletedAt, e.ActualValue, e.Notes, e.Labels, e.IsDone);
}
