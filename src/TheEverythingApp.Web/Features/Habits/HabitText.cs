using TheEverythingApp.Contracts.Features.Habits;

namespace TheEverythingApp.Web.Features.Habits;

public static class HabitText
{
	// For example "5 km". Null for a Binary habit or a Quantified habit without a target.
	public static string? Target(HabitResponse habit) =>
		habit.TrackingType == TrackingType.Quantified && (habit.TargetValue.HasValue || !string.IsNullOrEmpty(habit.TargetUnit))
			? $"{habit.TargetValue:0.##} {habit.TargetUnit}".Trim()
			: null;

	public static string Value(decimal? value, HabitResponse habit) =>
		value.HasValue ? $"{value:0.##} {habit.TargetUnit}".Trim() : "";

	public static string Date(DateOnly date) => date.ToString("ddd d MMM yyyy");

	public static string Percent(double rate) => $"{rate:0.#}%";
}
