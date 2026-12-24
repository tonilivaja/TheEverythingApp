using TheEverythingApp.Application.Common;
using TheEverythingApp.Contracts.Features.Habits;
using TheEverythingApp.Contracts.Features.Workouts;
using TheEverythingApp.Infrastructure.Features.Habits;
using TheEverythingApp.Infrastructure.Features.Workouts;
using static TheEverythingApp.Tests.TestDates;

namespace TheEverythingApp.Tests.Integration;

// Dates are in June 2026, before the habits' creation time, so the habits start on their first entry.
public class HabitServiceTests : DatabaseTest
{
	private HabitService Service => new(Db);

	[Test]
	public async Task A_date_can_have_only_one_entry()
	{
		var habit = await Service.CreateAsync(Binary("Gym", 3));
		await Service.LogEntryAsync(habit.Id, new LogEntryRequest(D("2026-06-01"), null, null));

		await Assert.ThrowsAsync<RuleViolationException>(() => Service.LogEntryAsync(habit.Id, new LogEntryRequest(D("2026-06-01"), null, null)));
	}

	[Test]
	public async Task Labels_are_trimmed_and_deduplicated_and_kept_only_on_done_days()
	{
		var habit = await Service.CreateAsync(Binary("Gym", 3) with { UsesLabels = true });

		var done = await Service.LogEntryAsync(habit.Id, new LogEntryRequest(D("2026-06-01"), null, null, [" Push ", "push", "", "Legs"]));
		var notDone = await Service.LogEntryAsync(habit.Id, new LogEntryRequest(D("2026-06-02"), null, null, ["Push"], IsDone: false));

		Assert.That(done!.Labels, Is.EqualTo(new[] { "Push", "Legs" }));
		Assert.That(notDone!.Labels, Is.Empty);
	}

	[Test]
	public async Task A_quantified_entry_is_always_done()
	{
		var habit = await Service.CreateAsync(new CreateHabitRequest("Steps", null, TrackingType.Quantified, 10000, "steps"));

		var entry = await Service.LogEntryAsync(habit.Id, new LogEntryRequest(D("2026-06-01"), 8000, null, IsDone: false));

		Assert.That(entry!.IsDone, Is.True);
	}

	// Weeks of June 2026 with "at least 3 days": 1.6. on track, 8.6. on track, 15.6. missed, and the current
	// week (22.6., today is Wednesday 24.6.) already on track.
	[Test]
	public async Task Week_streaks()
	{
		var habit = await Service.CreateAsync(Binary("Gym", 3));
		await LogAsync(habit.Id, done: ["2026-06-01", "2026-06-03", "2026-06-05", "2026-06-08", "2026-06-09", "2026-06-10",
			"2026-06-15", "2026-06-22", "2026-06-23", "2026-06-24"],
			notDone: ["2026-06-16", "2026-06-17", "2026-06-18", "2026-06-19", "2026-06-20"]);

		var stats = await Service.GetStatsAsync(habit.Id, D("2026-06-24"));

		Assert.That(stats!.CurrentWeekStreak, Is.EqualTo(1));
		Assert.That(stats.LongestWeekStreak, Is.EqualTo(2));
		Assert.That(stats.RecentWeeks, Is.EqualTo(3));
		Assert.That(stats.RecentWeeksOnTrack, Is.EqualTo(2));
		Assert.That(stats.TotalCompletions, Is.EqualTo(10));
		Assert.That(stats.CompletedToday, Is.True);
	}

	[Test]
	public async Task A_finished_week_without_entries_ends_the_streak()
	{
		var habit = await Service.CreateAsync(Binary("Gym", 3));
		await LogAsync(habit.Id, done: ["2026-06-01", "2026-06-02", "2026-06-03", "2026-06-08", "2026-06-09", "2026-06-10",
			"2026-06-22"], notDone: []);

		// The week of 15.6. has no entries at all: it is finished but open, so the streak ends there.
		var stats = await Service.GetStatsAsync(habit.Id, D("2026-06-24"));

		Assert.That(stats!.CurrentWeekStreak, Is.EqualTo(0));
		Assert.That(stats.LongestWeekStreak, Is.EqualTo(2));
	}

	[Test]
	public async Task Only_one_habit_can_be_filled_in_from_workouts()
	{
		await Service.CreateAsync(Binary("Training", 3) with { LinkedToWorkouts = true });

		await Assert.ThrowsAsync<RuleViolationException>(() => Service.CreateAsync(Binary("Training 2", 3) with { LinkedToWorkouts = true }));
	}

	[Test]
	public async Task The_habit_linked_to_workouts_takes_its_entries_from_the_workouts()
	{
		var habit = await Service.CreateAsync(Binary("Training", 3) with { LinkedToWorkouts = true });
		var workouts = new WorkoutService(Db);
		var push = await workouts.CreateTypeAsync(new CreateWorkoutTypeRequest("Push", WorkoutKind.Strength));
		await workouts.LogWorkoutAsync(new LogWorkoutRequest(D("2026-06-01"), push.Id));
		await workouts.LogWorkoutAsync(new LogWorkoutRequest(D("2026-06-03"), push.Id));

		var entries = (await Service.GetEntriesAsync(habit.Id, D("2026-06-01"), D("2026-06-05"), D("2026-06-05")))
			.OrderBy(e => e.CompletedAt)
			.ToList();

		// Days without a workout are not done up to yesterday; today without a workout has no entry yet.
		Assert.That(entries.Select(e => (e.CompletedAt, e.IsDone)), Is.EqualTo(new[]
		{
			(D("2026-06-01"), true), (D("2026-06-02"), false), (D("2026-06-03"), true), (D("2026-06-04"), false)
		}));
		Assert.That(entries[0].Labels, Is.EqualTo(new[] { "Push" }));
		await Assert.ThrowsAsync<RuleViolationException>(() => Service.LogEntryAsync(habit.Id, new LogEntryRequest(D("2026-06-02"), null, null)));
	}

	private static CreateHabitRequest Binary(string name, int weeklyGoalDays) =>
		new(name, null, TrackingType.Binary, null, null, GoalDirection.AtLeast, weeklyGoalDays);

	private async Task LogAsync(int habitId, string[] done, string[] notDone)
	{
		foreach (var date in done)
			await Service.LogEntryAsync(habitId, new LogEntryRequest(D(date), null, null));
		foreach (var date in notDone)
			await Service.LogEntryAsync(habitId, new LogEntryRequest(D(date), null, null, IsDone: false));
	}
}
