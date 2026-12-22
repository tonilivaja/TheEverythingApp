using TheEverythingApp.Contracts.Features.Habits;

namespace TheEverythingApp.Application.Features.Habits;

public class Habit
{
	public int Id { get; private set; }
	public string Name { get; set; } = string.Empty;
	public string? Description { get; set; }
	public TrackingType TrackingType { get; set; }
	public decimal? TargetValue { get; set; }
	public string? TargetUnit { get; set; }
	public bool IsActive { get; set; } = true;
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
	public GoalDirection GoalDirection { get; set; } = GoalDirection.AtLeast;
	public int? WeeklyGoalDays { get; set; }
	public bool UsesLabels { get; set; }
	public int SortOrder { get; set; }
	// Set when the habit is created and never changed. The habit has no entries of its own: a day is done when
	// it has a workout. At most one habit has it, and it is always first in the habit lists.
	public bool LinkedToWorkouts { get; set; }

	public ICollection<HabitEntry> Entries { get; set; } = [];
}
