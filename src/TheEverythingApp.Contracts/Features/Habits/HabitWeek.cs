namespace TheEverythingApp.Contracts.Features.Habits;

public enum WeekResult
{
	// The week has not started yet.
	Future,
	// The habit has no goal.
	NoGoal,
	// Not decided yet: the days without an entry (or without a value) could still change the result.
	Open,
	OnTrack,
	Missed
}

// The parts of an entry that the week rules need.
public readonly record struct WeekEntry(bool IsDone, decimal? ActualValue);

// Done: Binary days marked done, or Quantified days with a value. Open: days without an entry (Binary)
// or without a value (Quantified). Average: the average of the Quantified values, null without values.
public record WeekOutcome(WeekResult Result, bool Finished, int Done, int Open, decimal? Average);

// The weekly goal rules, shared by the API (week streaks) and the client (summary rows), so both decide
// the same way. The rules are described in roadmap.md, "Habits month view".
public static class HabitWeek
{
	public static DateOnly MondayOf(DateOnly date) => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

	// entries: the entries of the 7 days of the week that starts on weekStart (a Monday).
	public static WeekOutcome Evaluate(
		TrackingType trackingType, GoalDirection direction, int? weeklyGoalDays, decimal? targetValue,
		IReadOnlyCollection<WeekEntry> entries, DateOnly weekStart, DateOnly today)
	{
		if (weekStart > today)
			return new WeekOutcome(WeekResult.Future, false, 0, 7, null);

		var finished = weekStart.AddDays(6) < today;
		var atMost = direction == GoalDirection.AtMost;

		if (trackingType == TrackingType.Binary)
		{
			var done = entries.Count(e => e.IsDone);
			var open = 7 - entries.Count;

			if (weeklyGoalDays is not { } goal)
				return new WeekOutcome(WeekResult.NoGoal, finished, done, open, null);

			// The result is decided as soon as the open days can no longer change it, also in the current week.
			var most = done + open;
			var result = (atMost ? most <= goal : done >= goal) ? WeekResult.OnTrack
				: (atMost ? done > goal : most < goal) ? WeekResult.Missed
				: WeekResult.Open;
			return new WeekOutcome(result, finished, done, open, null);
		}

		var values = entries.Where(e => e.ActualValue.HasValue).Select(e => e.ActualValue!.Value).ToList();
		decimal? average = values.Count > 0 ? values.Average() : null;
		var missing = 7 - values.Count;

		// The average is compared with the target only when the week is over and all 7 days have a value.
		var quantifiedResult = targetValue is not { } target ? WeekResult.NoGoal
			: !finished || missing > 0 ? WeekResult.Open
			: (atMost ? average <= target : average >= target) ? WeekResult.OnTrack
			: WeekResult.Missed;
		return new WeekOutcome(quantifiedResult, finished, values.Count, missing, average);
	}
}
