using TheEverythingApp.Contracts.Features.Habits;
using TheEverythingApp.Web.Features.Habits;
using static TheEverythingApp.Tests.TestDates;

namespace TheEverythingApp.Tests.Habits;

[SetCulture("en-US")]
public class MonthGridTests
{
	[Test]
	public void WeekStarts_includes_the_split_weeks_at_both_ends()
	{
		// December 2026 starts on a Tuesday and ends on a Thursday.
		var weeks = MonthGrid.WeekStarts(2026, 12);

		Assert.That(weeks, Is.EqualTo(new[] { D("2026-11-30"), D("2026-12-07"), D("2026-12-14"), D("2026-12-21"), D("2026-12-28") }));
		Assert.That(MonthGrid.IsSplit(weeks[0]), Is.True);
		Assert.That(MonthGrid.IsSplit(weeks[1]), Is.False);
		Assert.That(MonthGrid.IsSplit(weeks[^1]), Is.True);
	}

	// Binary: done is green for "at least" habits and red for "at most" habits.
	[TestCase(GoalDirection.AtLeast, true, SummaryState.Green)]
	[TestCase(GoalDirection.AtLeast, false, SummaryState.Red)]
	[TestCase(GoalDirection.AtMost, true, SummaryState.Red)]
	[TestCase(GoalDirection.AtMost, false, SummaryState.Green)]
	public void DayState_of_a_binary_habit(GoalDirection direction, bool isDone, SummaryState expected)
	{
		var habit = Habit(TrackingType.Binary, direction, weeklyGoalDays: 3);

		Assert.That(MonthGrid.DayState(habit, Entry(isDone: isDone)), Is.EqualTo(expected));
	}

	[TestCase(GoalDirection.AtMost, 2500, SummaryState.Red)]
	[TestCase(GoalDirection.AtMost, 2200, SummaryState.Green)]
	[TestCase(GoalDirection.AtLeast, 9999, SummaryState.Red)]
	[TestCase(GoalDirection.AtLeast, 10000, SummaryState.Green)]
	public void DayState_of_a_quantified_habit_compares_with_the_target(GoalDirection direction, int value, SummaryState expected)
	{
		var target = direction == GoalDirection.AtMost ? 2200m : 10000m;
		var habit = Habit(TrackingType.Quantified, direction, target: target);

		Assert.That(MonthGrid.DayState(habit, Entry(value: value)), Is.EqualTo(expected));
	}

	[Test]
	public void DayState_is_none_without_an_entry_a_target_or_a_value()
	{
		var withTarget = Habit(TrackingType.Quantified, GoalDirection.AtLeast, target: 10000);
		var withoutTarget = Habit(TrackingType.Quantified, GoalDirection.AtLeast);

		Assert.That(MonthGrid.DayState(withTarget, null), Is.EqualTo(SummaryState.None));
		Assert.That(MonthGrid.DayState(withTarget, Entry(value: null)), Is.EqualTo(SummaryState.None));
		Assert.That(MonthGrid.DayState(withoutTarget, Entry(value: 5000)), Is.EqualTo(SummaryState.None));
	}

	[Test]
	public void Summarize_shows_the_missing_days_of_a_finished_binary_week()
	{
		var habit = Habit(TrackingType.Binary, GoalDirection.AtLeast, weeklyGoalDays: 3);
		var entries = new[] { Entry(D("2026-12-14"), isDone: true), Entry(D("2026-12-15"), isDone: true) };

		var summary = MonthGrid.Summarize(habit, entries, D("2026-12-14"), Today);

		Assert.That(summary.Text, Is.EqualTo("5 missing"));
		Assert.That(summary.State, Is.EqualTo(SummaryState.Neutral));
	}

	[Test]
	public void Summarize_shows_a_missed_quantified_week_in_red_with_the_rounded_average()
	{
		var habit = Habit(TrackingType.Quantified, GoalDirection.AtLeast, target: 10000);
		var entries = Enumerable.Range(0, 7).Select(i => Entry(D("2026-12-14").AddDays(i), value: 9000.4m)).ToList();

		var summary = MonthGrid.Summarize(habit, entries, D("2026-12-14"), Today);

		Assert.That(summary.Text, Is.EqualTo("9,000"));
		Assert.That(summary.State, Is.EqualTo(SummaryState.Red));
	}

	[TestCase(TrackingType.Quantified, GoalDirection.AtMost, 2200, null, "kcal", "≤ 2,200 kcal")]
	[TestCase(TrackingType.Quantified, GoalDirection.AtLeast, 10000, null, null, "≥ 10,000")]
	[TestCase(TrackingType.Binary, GoalDirection.AtLeast, null, 4, null, "≥ 4/7")]
	[TestCase(TrackingType.Binary, GoalDirection.AtLeast, null, null, null, "")]
	public void GoalShort(TrackingType type, GoalDirection direction, int? target, int? days, string? unit, string expected)
	{
		var habit = Habit(type, direction, target, days, unit);

		Assert.That(MonthGrid.GoalShort(habit), Is.EqualTo(expected));
	}

	internal static HabitResponse Habit(TrackingType type, GoalDirection direction, decimal? target = null,
		int? weeklyGoalDays = null, string? unit = null) =>
		new(1, "Test", null, type, target, unit, true, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
			direction, weeklyGoalDays, false, 0, false);

	internal static HabitEntryResponse Entry(DateOnly? date = null, decimal? value = null, bool isDone = true) =>
		new(1, 1, date ?? Today, value, null, [], isDone);
}
