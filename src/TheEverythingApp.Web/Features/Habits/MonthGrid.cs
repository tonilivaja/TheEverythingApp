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
	// A week runs Monday to Sunday and belongs to the month in which its Monday falls.
	public static IReadOnlyList<DateOnly> WeekStarts(int year, int month)
	{
		var first = new DateOnly(year, month, 1);
		var monday = first.AddDays((7 + (int)DayOfWeek.Monday - (int)first.DayOfWeek) % 7);

		var weeks = new List<DateOnly>();
		for (var start = monday; start.Month == month; start = start.AddDays(7))
			weeks.Add(start);
		return weeks;
	}

	public static DateOnly MondayOf(DateOnly date) => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

	// The month whose page shows this date.
	public static (int Year, int Month) MonthOf(DateOnly date)
	{
		var monday = MondayOf(date);
		return (monday.Year, monday.Month);
	}

	public static WeekSummary Summarize(HabitResponse habit, IReadOnlyCollection<HabitEntryResponse> weekEntries, DateOnly weekStart, DateOnly today)
	{
		if (weekStart > today)
			return new WeekSummary("", SummaryState.None);

		var finished = weekStart.AddDays(6) < today;
		var atMost = habit.GoalDirection == GoalDirection.AtMost;

		if (habit.TrackingType == TrackingType.Binary)
		{
			// Every day is done (✓), not done (✗), or open (no entry yet).
			var done = weekEntries.Count(e => e.IsDone);
			var open = 7 - weekEntries.Count;
			var text = $"{done}/7";

			if (habit.WeeklyGoalDays is not { } goal)
			{
				return finished && open > 0
					? Missing(open)
					: new WeekSummary(text, SummaryState.None);
			}

			// The color is shown as soon as the open days can no longer change it,
			// also in the current week: at least 4 with 4 ✓ is green, with 4 ✗ it is red.
			var most = done + open;
			var certainGreen = atMost ? most <= goal : done >= goal;
			var certainRed = atMost ? done > goal : most < goal;
			var goalText = $"{(atMost ? "At most" : "At least")} {goal} {(goal == 1 ? "day" : "days")}";

			if (certainGreen)
				return new WeekSummary(text, SummaryState.Green, goalText);
			if (certainRed)
				return new WeekSummary(text, SummaryState.Red, goalText);
			return finished
				? Missing(open)
				: new WeekSummary(text, SummaryState.Neutral, $"{goalText}; the week is not over");
		}

		var values = weekEntries
			.Where(e => e.ActualValue.HasValue)
			.Select(e => e.ActualValue!.Value)
			.ToList();

		if (!finished)
		{
			return values.Count == 0
				? new WeekSummary("", SummaryState.Neutral)
				: new WeekSummary(Average(values.Average()), SummaryState.Neutral,
					$"Average of {values.Count} {(values.Count == 1 ? "day" : "days")} so far; the week is not over");
		}

		var missing = 7 - values.Count;
		if (missing > 0)
			return new WeekSummary($"{missing} missing", SummaryState.Neutral, "The average is shown when all 7 days have a value");

		var average = values.Average();
		if (habit.TargetValue is not { } target)
			return new WeekSummary(Average(average), SummaryState.None);

		// The color compares the exact average; the text is rounded.
		var green = atMost ? average <= target : average >= target;
		return new WeekSummary(Average(average), green ? SummaryState.Green : SummaryState.Red,
			$"Average {Number(average)}, goal {(atMost ? "at most" : "at least")} {Number(target)}");
	}

	private static WeekSummary Missing(int days) =>
		new($"{days} missing", SummaryState.Neutral, "Mark every day as done (✓) or not done (✗) to see the result");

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
