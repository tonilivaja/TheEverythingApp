using System.Globalization;
using TheEverythingApp.Contracts.Features.Habits;

namespace TheEverythingApp.Web.Features.Habits;

// One cell of the year view: the result, an optional second line, and an explanation (shown as a tooltip).
public record YearCell(string Text, SummaryState State, string? Sub = null, string? Hint = null)
{
	public static readonly YearCell Empty = new("", SummaryState.None);
}

// The rules of the year view, as recorded in features.md ("Habits pages"). Weeks are judged with
// HabitWeek.Evaluate, the same rules as the summary rows of the month view and the week streaks.
public static class YearGrid
{
	// The Mondays of the weeks that count in a month: the weeks whose Thursday falls in it (the ISO rule),
	// so every week counts in exactly one month.
	public static IReadOnlyList<DateOnly> WeeksOfMonth(int year, int month)
	{
		var first = new DateOnly(year, month, 1);
		var thursday = first.AddDays(((int)DayOfWeek.Thursday - (int)first.DayOfWeek + 7) % 7);

		var weeks = new List<DateOnly>();
		for (var day = thursday; day.Month == month; day = day.AddDays(7))
			weeks.Add(day.AddDays(-3));
		return weeks;
	}

	// The days whose entries the year view needs: all days of the year and all days of its weeks.
	public static (DateOnly From, DateOnly To) Range(int year)
	{
		var firstDay = new DateOnly(year, 1, 1);
		var lastDay = new DateOnly(year, 12, 31);
		var firstWeek = WeeksOfMonth(year, 1)[0];
		var lastWeekEnd = WeeksOfMonth(year, 12)[^1].AddDays(6);
		return (firstWeek < firstDay ? firstWeek : firstDay, lastWeekEnd > lastDay ? lastWeekEnd : lastDay);
	}

	// The day the habit started: the day it was created, or its first entry if that is earlier (imported entries).
	public static DateOnly StartOf(HabitResponse habit, IEnumerable<HabitEntryResponse> entries)
	{
		var created = DateOnly.FromDateTime(habit.CreatedAt.ToLocalTime());
		var first = entries.Select(e => e.CompletedAt).DefaultIfEmpty(created).Min();
		return first < created ? first : created;
	}

	// The result of one habit in one month. entry: the habit's entry for a date, or null.
	public static YearCell Month(HabitResponse habit, Func<DateOnly, HabitEntryResponse?> entry, DateOnly start,
		int year, int month, DateOnly today)
	{
		var first = new DateOnly(year, month, 1);
		var last = first.AddMonths(1).AddDays(-1);
		if (first > today || last < start)
			return YearCell.Empty;

		var finished = last < today;
		var days = Days(Max(first, start), Min(last, today)).ToList();

		if (habit.TrackingType == TrackingType.Quantified)
		{
			var values = days.Select(d => entry(d)?.ActualValue).OfType<decimal>().ToList();
			var missing = days.Count(d => d < today && entry(d)?.ActualValue is null);
			if (values.Count == 0 && missing == 0)
				return YearCell.Empty;

			if (!finished)
			{
				return values.Count == 0
					? new YearCell("", SummaryState.Neutral)
					: new YearCell(MonthGrid.Average(values.Average()), SummaryState.Neutral, null,
						$"Average of {Days(values.Count)} so far; the month is not over");
			}

			if (missing > 0)
				return new YearCell($"{missing} missing", SummaryState.Neutral, null, "The average is shown when every day has a value");

			var average = values.Average();
			if (habit.TargetValue is not { } target)
				return new YearCell(MonthGrid.Average(average), SummaryState.None, null, "Average per day");

			var atMost = habit.GoalDirection == GoalDirection.AtMost;
			var met = atMost ? average <= target : average >= target;
			return new YearCell(MonthGrid.Average(average), met ? SummaryState.Green : SummaryState.Red, null,
				$"Average {MonthGrid.Number(average)}, goal {(atMost ? "at most" : "at least")} {MonthGrid.Number(target)}");
		}

		var done = days.Count(d => entry(d) is { IsDone: true });

		if (habit.WeeklyGoalDays is null)
			return new YearCell($"{done}/{days.Count}", SummaryState.None, null, "Days done");

		var weeks = Weeks(habit, entry, start, year, month, today);
		var onTrack = weeks.Count(r => r == WeekResult.OnTrack);
		var missed = weeks.Count(r => r == WeekResult.Missed);
		var open = weeks.Count(r => r == WeekResult.Open);
		var text = $"{onTrack}/{weeks.Count}";
		var sub = Days(done);
		const string rule = "Weeks on track; a week counts in the month of its Thursday";

		if (!finished)
			return new YearCell(text, SummaryState.Neutral, sub, $"{rule}. The month is not over");
		if (missed > 0)
			return new YearCell(text, SummaryState.Red, sub, $"{rule}. {missed} {(missed == 1 ? "week" : "weeks")} missed the goal");
		if (open > 0)
			return new YearCell(text, SummaryState.Neutral, sub, $"{rule}. {open} {(open == 1 ? "week is" : "weeks are")} not decided: days are not filled in");
		return new YearCell(text, SummaryState.Green, sub, $"{rule}. Every week was on track");
	}

	// The total of one habit for the year, without a color.
	public static YearCell Total(HabitResponse habit, Func<DateOnly, HabitEntryResponse?> entry, DateOnly start, int year, DateOnly today)
	{
		var first = new DateOnly(year, 1, 1);
		var last = new DateOnly(year, 12, 31);
		if (first > today || last < start)
			return YearCell.Empty;

		var days = Days(Max(first, start), Min(last, today)).ToList();

		if (habit.TrackingType == TrackingType.Quantified)
		{
			var values = days.Select(d => entry(d)?.ActualValue).OfType<decimal>().ToList();
			return values.Count == 0
				? YearCell.Empty
				: new YearCell(MonthGrid.Average(values.Average()), SummaryState.None, Days(values.Count), "Average per day of the days with a value");
		}

		var done = days.Count(d => entry(d) is { IsDone: true });
		if (habit.WeeklyGoalDays is null)
			return new YearCell(Days(done), SummaryState.None, null, "Days done");

		var weeks = Enumerable.Range(1, 12).SelectMany(m => Weeks(habit, entry, start, year, m, today)).ToList();
		return new YearCell($"{weeks.Count(r => r == WeekResult.OnTrack)}/{weeks.Count}", SummaryState.None, Days(done),
			"Weeks on track this year");
	}

	// The results of the weeks of a month that have started and are not before the habit's start.
	private static List<WeekResult> Weeks(HabitResponse habit, Func<DateOnly, HabitEntryResponse?> entry, DateOnly start,
		int year, int month, DateOnly today) =>
		WeeksOfMonth(year, month)
			.Where(monday => monday <= today && monday.AddDays(6) >= start)
			.Select(monday => HabitWeek.Evaluate(habit.TrackingType, habit.GoalDirection, habit.WeeklyGoalDays, habit.TargetValue,
				Days(monday, monday.AddDays(6)).Select(entry).OfType<HabitEntryResponse>()
					.Select(e => new WeekEntry(e.IsDone, e.ActualValue)).ToList(),
				monday, today).Result)
			.ToList();

	private static IEnumerable<DateOnly> Days(DateOnly from, DateOnly to)
	{
		for (var day = from; day <= to; day = day.AddDays(1))
			yield return day;
	}

	private static string Days(int count) => count == 1 ? "1 day" : $"{count.ToString("#,0", CultureInfo.CurrentCulture)} days";

	private static DateOnly Max(DateOnly a, DateOnly b) => a > b ? a : b;

	private static DateOnly Min(DateOnly a, DateOnly b) => a < b ? a : b;
}
