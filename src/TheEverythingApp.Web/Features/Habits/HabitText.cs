using TheEverythingApp.Contracts.Features.Habits;

namespace TheEverythingApp.Web.Features.Habits;

public static class HabitText
{
	// For example "At least 10,000 steps per day" or "At most 2 days per week". Null when the habit has no goal.
	public static string? Goal(HabitResponse habit)
	{
		var direction = habit.GoalDirection == GoalDirection.AtMost ? "At most" : "At least";

		if (habit.TrackingType == TrackingType.Quantified)
			return habit.TargetValue.HasValue ? $"{direction} {Value(habit.TargetValue, habit)} per day" : null;

		return habit.WeeklyGoalDays is { } days ? $"{direction} {days} {(days == 1 ? "day" : "days")} per week" : null;
	}

	public static string Value(decimal? value, HabitResponse habit) =>
		value.HasValue ? $"{value:#,0.##} {habit.TargetUnit}".Trim() : "";

	// "Not done", amount, labels and notes of an entry, separated by " · ". Empty when the entry has none of them.
	public static string EntrySummary(HabitEntryResponse entry, HabitResponse habit) =>
		string.Join(" · ", new[]
		{
			entry.IsDone ? "" : "Not done",
			Value(entry.ActualValue, habit),
			string.Join(", ", entry.Labels),
			entry.Notes ?? ""
		}.Where(part => part.Length > 0));

	public static string Date(DateOnly date) => date.ToString("ddd dd.MM.yyyy.");

	public static string Percent(double rate) => $"{rate:0.#}%";
}
