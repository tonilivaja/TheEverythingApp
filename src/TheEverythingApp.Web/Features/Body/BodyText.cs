using System.Globalization;
using TheEverythingApp.Contracts.Features.Body;
using TheEverythingApp.Web.Features.Habits;

namespace TheEverythingApp.Web.Features.Body;

// Texts, colors and numbers for the body log pages.
public static class BodyText
{
	// A measurement older than this is shown in amber on the Body log page.
	public const int StaleDays = 30;

	// The periods of the charts and the "change in period" numbers, in days; 0 is all measurements.
	public static readonly int[] Periods = [90, 365, 0];

	public static string PeriodName(int days) => days switch { 90 => "3 months", 365 => "12 months", _ => "All" };

	public static string Date(DateOnly date) => HabitText.Date(date);

	// For example "82.4 kg".
	public static string Value(decimal value, string unit) => $"{Number(value)} {unit}".Trim();

	public static string Number(decimal value) => value.ToString("#,0.##", CultureInfo.CurrentCulture);

	// For example "+0.4 kg", "−1.2 kg" or "±0 kg".
	public static string Change(decimal delta, string unit) =>
		delta switch
		{
			> 0 => $"+{Value(delta, unit)}",
			< 0 => $"−{Value(-delta, unit)}",
			_ => $"±0 {unit}".Trim()
		};

	// "good" when the change goes the way of the goal, "bad" when it goes the other way, "" without a goal or a change.
	public static string ChangeClass(BodyGoal goal, decimal delta) =>
		goal == BodyGoal.None || delta == 0 ? ""
		: (goal == BodyGoal.Decrease) == (delta < 0) ? "good"
		: "bad";

	public static string Goal(BodyGoal goal) => goal switch
	{
		BodyGoal.Decrease => "Lower is better",
		BodyGoal.Increase => "Higher is better",
		_ => "No direction"
	};

	// For example "today", "3 days ago", "2 weeks ago", "4 months ago".
	public static string Ago(DateOnly date, DateOnly today)
	{
		var days = today.DayNumber - date.DayNumber;
		return days switch
		{
			<= 0 => "today",
			1 => "yesterday",
			< 14 => $"{days} days ago",
			< 60 => $"{days / 7} weeks ago",
			< 730 => $"{days / 30} months ago",
			_ => $"{days / 365} years ago"
		};
	}

	// The first day of a period that ends today; for "All", the first measurement (or today without one).
	public static DateOnly PeriodStart(int days, DateOnly today, IEnumerable<BodyMeasurementResponse> measurements) =>
		days > 0 ? today.AddDays(-days) : measurements.Select(m => (DateOnly?)m.Date).Min() ?? today;

	// True when the latest value has reached the target, in the direction of the goal.
	public static bool TargetReached(BodyMeasureResponse measure, decimal latest) =>
		measure.TargetValue is { } target && measure.Goal switch
		{
			BodyGoal.Decrease => latest <= target,
			BodyGoal.Increase => latest >= target,
			_ => latest == target
		};

	// The share of the way from the first measurement to the target, 0 to 1. Null without a target.
	public static double? Progress(BodyMeasureResponse measure, decimal first, decimal latest)
	{
		if (measure.TargetValue is not { } target)
			return null;
		if (TargetReached(measure, latest))
			return 1;
		if (first == target)
			return 0;
		return Math.Clamp((double)((first - latest) / (first - target)), 0, 1);
	}

	// For example "Target 80 kg · 2.4 kg to go" or "Target 80 kg · reached"; without the label "80 kg · 2.4 kg to go".
	public static string? TargetText(BodyMeasureResponse measure, decimal? latest, bool label = true)
	{
		if (measure.TargetValue is not { } target)
			return null;
		var text = label ? $"Target {Value(target, measure.Unit)}" : Value(target, measure.Unit);
		if (latest is not { } value)
			return text;
		return TargetReached(measure, value) ? $"{text} · reached" : $"{text} · {Value(Math.Abs(target - value), measure.Unit)} to go";
	}
}
