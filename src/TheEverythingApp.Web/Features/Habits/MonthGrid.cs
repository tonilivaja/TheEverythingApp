using System.Globalization;
using TheEverythingApp.Contracts.Features.Habits;

namespace TheEverythingApp.Web.Features.Habits;

public enum SummaryState
{
	// No goal, or nothing to show yet.
	None,
	// The week is not finished, or values are missing.
	Neutral,
	Green,
	Red
}

// The summary cell of one habit for one week. Hint explains the cell (shown as a tooltip).
public record WeekSummary(string Text, SummaryState State, string? Hint = null);

// The rules of the month view, as recorded in roadmap.md ("Habits month view").
public static class MonthGrid
{
	// The Mondays of the weeks (Monday to Sunday) that have at least one day in the month. The month page shows
	// only the days of the month, so the first and the last week can be shorter than 7 days.
	public static IReadOnlyList<DateOnly> WeekStarts(int year, int month)
	{
		var first = new DateOnly(year, month, 1);
		var last = first.AddMonths(1).AddDays(-1);

		var weeks = new List<DateOnly>();
		for (var start = MondayOf(first); start <= last; start = start.AddDays(7))
			weeks.Add(start);
		return weeks;
	}

	public static DateOnly MondayOf(DateOnly date) => HabitWeek.MondayOf(date);

	// True when the week starting on weekStart has days in another month.
	public static bool IsSplit(DateOnly weekStart) => weekStart.Month != weekStart.AddDays(6).Month;

	// For example "28.12. – 03.01.".
	public static string WeekRange(DateOnly weekStart) =>
		$"{weekStart.ToString("dd.MM.", CultureInfo.InvariantCulture)} – {weekStart.AddDays(6).ToString("dd.MM.", CultureInfo.InvariantCulture)}";

	// The text and color of a week summary. The result itself comes from HabitWeek.Evaluate (Contracts),
	// which the API uses for the week streaks as well.
	public static WeekSummary Summarize(HabitResponse habit, IReadOnlyCollection<HabitEntryResponse> weekEntries, DateOnly weekStart, DateOnly today)
	{
		var outcome = HabitWeek.Evaluate(habit.TrackingType, habit.GoalDirection, habit.WeeklyGoalDays, habit.TargetValue,
			weekEntries.Select(e => new WeekEntry(e.IsDone, e.ActualValue)).ToList(), weekStart, today);

		if (outcome.Result == WeekResult.Future)
			return new WeekSummary("", SummaryState.None);

		var atMost = habit.GoalDirection == GoalDirection.AtMost;

		if (habit.TrackingType == TrackingType.Binary)
		{
			var text = $"{outcome.Done}/7";
			var goal = habit.WeeklyGoalDays ?? 0;
			var goalText = $"{(atMost ? "At most" : "At least")} {goal} {(goal == 1 ? "day" : "days")}";

			return outcome.Result switch
			{
				WeekResult.OnTrack => new WeekSummary(text, SummaryState.Green, goalText),
				WeekResult.Missed => new WeekSummary(text, SummaryState.Red, goalText),
				_ when outcome.Finished && outcome.Open > 0 => Missing(outcome.Open),
				WeekResult.NoGoal => new WeekSummary(text, SummaryState.None),
				_ => new WeekSummary(text, SummaryState.Neutral, $"{goalText}; the week is not over")
			};
		}

		if (!outcome.Finished)
		{
			return outcome.Average is not { } soFar
				? new WeekSummary("", SummaryState.Neutral)
				: new WeekSummary(Average(soFar), SummaryState.Neutral,
					$"Average of {outcome.Done} {(outcome.Done == 1 ? "day" : "days")} so far; the week is not over");
		}

		if (outcome.Open > 0)
			return new WeekSummary($"{outcome.Open} missing", SummaryState.Neutral, "The average is shown when all 7 days have a value");

		var average = outcome.Average!.Value;
		if (habit.TargetValue is not { } target)
			return new WeekSummary(Average(average), SummaryState.None);

		// The color compares the exact average; the text is rounded.
		return new WeekSummary(Average(average), outcome.Result == WeekResult.OnTrack ? SummaryState.Green : SummaryState.Red,
			$"Average {Number(average)}, goal {(atMost ? "at most" : "at least")} {Number(target)}");
	}

	private static WeekSummary Missing(int days) =>
		new($"{days} missing", SummaryState.Neutral, "Mark every day as done (✓) or not done (✗) to see the result");

	// A weekly goal: a target value (Quantified) or a number of days per week (Binary).
	public static bool HasGoal(HabitResponse habit) =>
		habit.TrackingType == TrackingType.Quantified ? habit.TargetValue.HasValue : habit.WeeklyGoalDays.HasValue;

	// The result of one day, shown as the color of the cell: Green when the day meets the goal's direction,
	// Red when it does not, None without an entry, or for a Quantified habit without a target or a value.
	// Binary: done is Green for "at least" habits and Red for "at most" habits, also without a weekly goal.
	// Quantified: the value compared with the daily target.
	public static SummaryState DayState(HabitResponse habit, HabitEntryResponse? entry)
	{
		if (entry is null)
			return SummaryState.None;

		var atMost = habit.GoalDirection == GoalDirection.AtMost;
		if (habit.TrackingType == TrackingType.Binary)
			return entry.IsDone != atMost ? SummaryState.Green : SummaryState.Red;

		if (habit.TargetValue is not { } target || entry.ActualValue is not { } value)
			return SummaryState.None;
		return (atMost ? value <= target : value >= target) ? SummaryState.Green : SummaryState.Red;
	}

	// For example "≥ 10,000", "≤ 2,200 kcal" or "≥ 4/7". Empty when the habit has no goal.
	public static string GoalShort(HabitResponse habit)
	{
		var sign = habit.GoalDirection == GoalDirection.AtMost ? "≤" : "≥";

		if (habit.TrackingType == TrackingType.Quantified)
			return habit.TargetValue is { } target ? $"{sign} {Number(target)} {habit.TargetUnit}".Trim() : "";

		return habit.WeeklyGoalDays is { } days ? $"{sign} {days}/7" : "";
	}

	// Averages of 100 or more as whole numbers (2,286 kcal), smaller ones with one decimal (7.5 h).
	public static string Average(decimal value) =>
		value.ToString(Math.Abs(value) >= 100 ? "#,0" : "#,0.#", CultureInfo.CurrentCulture);

	public static string Number(decimal value) => value.ToString("#,0.##", CultureInfo.CurrentCulture);

	public static int WeekNumber(DateOnly weekStart) => ISOWeek.GetWeekOfYear(weekStart.ToDateTime(TimeOnly.MinValue));
}
