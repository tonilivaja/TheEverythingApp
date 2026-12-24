using TheEverythingApp.Contracts.Features.Habits;
using static TheEverythingApp.Tests.TestDates;

namespace TheEverythingApp.Tests.Habits;

// The weekly goal rules (HabitWeek.Evaluate). Today is Wednesday 23.12.2026, so the week of 21.12. is the
// current week and the week of 14.12. is finished.
public class HabitWeekTests
{
	private static readonly DateOnly CurrentWeek = D("2026-12-21");
	private static readonly DateOnly FinishedWeek = D("2026-12-14");

	[TestCase("2026-12-21", "2026-12-21")]
	[TestCase("2026-12-23", "2026-12-21")]
	[TestCase("2026-12-27", "2026-12-21")]
	[TestCase("2027-01-01", "2026-12-28")]
	public void MondayOf_returns_the_monday_of_the_week(string date, string monday)
	{
		Assert.That(HabitWeek.MondayOf(D(date)), Is.EqualTo(D(monday)));
	}

	[Test]
	public void A_week_after_today_is_future()
	{
		var outcome = Binary(GoalDirection.AtLeast, 3, D("2026-12-28"), done: 0, notDone: 0);

		Assert.That(outcome.Result, Is.EqualTo(WeekResult.Future));
	}

	[Test]
	public void A_binary_habit_without_a_weekly_goal_has_no_result()
	{
		var outcome = Binary(GoalDirection.AtLeast, null, FinishedWeek, done: 7, notDone: 0);

		Assert.That(outcome.Result, Is.EqualTo(WeekResult.NoGoal));
	}

	// "At least N days": on track as soon as N days are done, missed as soon as the open days cannot reach N.
	[TestCase(3, 3, 0, WeekResult.OnTrack)]
	[TestCase(3, 1, 0, WeekResult.Open)]
	[TestCase(5, 2, 3, WeekResult.Missed)]
	[TestCase(5, 2, 2, WeekResult.Open)]
	public void At_least_in_the_current_week(int goal, int done, int notDone, WeekResult expected)
	{
		var outcome = Binary(GoalDirection.AtLeast, goal, CurrentWeek, done, notDone);

		Assert.That(outcome.Result, Is.EqualTo(expected));
		Assert.That(outcome.Finished, Is.False);
	}

	// "At most N days": missed as soon as more than N days are done, on track when the open days cannot exceed N.
	[TestCase(2, 3, 0, WeekResult.Missed)]
	[TestCase(2, 1, 4, WeekResult.Open)]
	[TestCase(2, 1, 5, WeekResult.OnTrack)]
	public void At_most_in_the_current_week(int goal, int done, int notDone, WeekResult expected)
	{
		var outcome = Binary(GoalDirection.AtMost, goal, CurrentWeek, done, notDone);

		Assert.That(outcome.Result, Is.EqualTo(expected));
	}

	[Test]
	public void A_finished_week_with_open_days_stays_open_when_they_could_change_the_result()
	{
		var outcome = Binary(GoalDirection.AtLeast, 3, FinishedWeek, done: 2, notDone: 0);

		Assert.That(outcome.Result, Is.EqualTo(WeekResult.Open));
		Assert.That(outcome.Finished, Is.True);
		Assert.That(outcome.Open, Is.EqualTo(5));
	}

	// Quantified: the average of all 7 days is compared with the target, once the week is over.
	[TestCase(GoalDirection.AtLeast, 10000, new[] { 10000, 12000, 9000, 11000, 10000, 8000, 10500 }, WeekResult.OnTrack)]
	[TestCase(GoalDirection.AtLeast, 10000, new[] { 9000, 9000, 9000, 9000, 9000, 9000, 9000 }, WeekResult.Missed)]
	[TestCase(GoalDirection.AtMost, 2200, new[] { 2000, 2000, 2000, 2000, 2000, 2000, 2500 }, WeekResult.OnTrack)]
	[TestCase(GoalDirection.AtMost, 2200, new[] { 2200, 2200, 2200, 2200, 2200, 2200, 2201 }, WeekResult.Missed)]
	public void Quantified_finished_week_compares_the_average(GoalDirection direction, int target, int[] values, WeekResult expected)
	{
		var outcome = Quantified(direction, target, FinishedWeek, values.Select(v => (decimal?)v));

		Assert.That(outcome.Result, Is.EqualTo(expected));
		Assert.That(outcome.Average, Is.EqualTo(values.Average(v => (decimal)v)));
	}

	[Test]
	public void Quantified_finished_week_with_a_missing_day_is_open()
	{
		var outcome = Quantified(GoalDirection.AtLeast, 10000, FinishedWeek, [20000, 20000, 20000, 20000, 20000, 20000]);

		Assert.That(outcome.Result, Is.EqualTo(WeekResult.Open));
		Assert.That(outcome.Open, Is.EqualTo(1));
	}

	[Test]
	public void Quantified_current_week_is_open_even_above_the_target()
	{
		var outcome = Quantified(GoalDirection.AtLeast, 10000, CurrentWeek, [20000, 20000, 20000]);

		Assert.That(outcome.Result, Is.EqualTo(WeekResult.Open));
		Assert.That(outcome.Average, Is.EqualTo(20000m));
	}

	[Test]
	public void Quantified_entries_without_a_value_do_not_count()
	{
		var outcome = Quantified(GoalDirection.AtLeast, 10000, FinishedWeek, [10000, 10000, 10000, 10000, 10000, 10000, null]);

		Assert.That(outcome.Done, Is.EqualTo(6));
		Assert.That(outcome.Result, Is.EqualTo(WeekResult.Open));
	}

	private static WeekOutcome Binary(GoalDirection direction, int? goal, DateOnly weekStart, int done, int notDone)
	{
		var entries = Enumerable.Repeat(new WeekEntry(true, null), done)
			.Concat(Enumerable.Repeat(new WeekEntry(false, null), notDone))
			.ToList();
		return HabitWeek.Evaluate(TrackingType.Binary, direction, goal, null, entries, weekStart, Today);
	}

	private static WeekOutcome Quantified(GoalDirection direction, decimal target, DateOnly weekStart, IEnumerable<decimal?> values)
	{
		var entries = values.Select(v => new WeekEntry(true, v)).ToList();
		return HabitWeek.Evaluate(TrackingType.Quantified, direction, null, target, entries, weekStart, Today);
	}
}
