using System.ComponentModel.DataAnnotations;
using TheEverythingApp.Contracts.Common;

namespace TheEverythingApp.Contracts.Features.Habits;

public record CreateHabitRequest(
	[Required]
	[MinLength(2, ErrorMessage = "Name must be at least 2 characters.")]
	[MaxLength(25, ErrorMessage = "Name cannot exceed 25 characters.")]
	string Name,

	[MaxLength(50, ErrorMessage = "Description cannot exceed 50 characters.")]
	string? Description,

	[Required]
	TrackingType TrackingType,

	decimal? TargetValue,

	[MaxLength(10, ErrorMessage = "Unit cannot exceed 10 characters.")]
	string? TargetUnit,

	// Applies to TargetValue for Quantified habits and to WeeklyGoalDays for Binary habits.
	GoalDirection GoalDirection = GoalDirection.AtLeast,

	// Binary habits only: how many days per week the habit should (AtLeast) or may (AtMost) be done.
	[Range(1, 7, ErrorMessage = "Weekly goal must be between 1 and 7 days.")]
	int? WeeklyGoalDays = null,

	// Binary habits only: entries carry free-text labels, such as the type of training.
	bool UsesLabels = false,

	// Binary habits only, and only one habit: the habit is filled in from the workouts (a day with a workout is
	// done, a past day without one is not done). Cannot be changed later. Implies UsesLabels = false.
	bool LinkedToWorkouts = false);

public record UpdateHabitRequest(
	[Required]
	[MinLength(2, ErrorMessage = "Name must be at least 2 characters.")]
	[MaxLength(25, ErrorMessage = "Name cannot exceed 25 characters.")]
	string Name,

	[MaxLength(50, ErrorMessage = "Description cannot exceed 50 characters.")]
	string? Description,

	decimal? TargetValue,

	[MaxLength(10, ErrorMessage = "Unit cannot exceed 10 characters.")]
	string? TargetUnit,

	bool IsActive,

	GoalDirection GoalDirection = GoalDirection.AtLeast,

	[Range(1, 7, ErrorMessage = "Weekly goal must be between 1 and 7 days.")]
	int? WeeklyGoalDays = null,

	bool UsesLabels = false);

public record LogEntryRequest(
	[Required]
	DateOnly CompletedAt,

	decimal? ActualValue,

	[MaxLength(500, ErrorMessage = "Notes cannot exceed 500 characters.")]
	string? Notes,

	// Stored only for habits with UsesLabels, and only when IsDone.
	[MaxLength(10, ErrorMessage = "An entry can have at most 10 labels.")]
	[ItemMaxLength(30, ErrorMessage = "A label cannot exceed 30 characters.")]
	List<string>? Labels = null,

	// False records that a Binary habit was not done. Ignored for Quantified habits (always true).
	bool IsDone = true);

// The date of an entry cannot be changed; delete the entry and log a new one.
public record UpdateEntryRequest(
	decimal? ActualValue,

	[MaxLength(500, ErrorMessage = "Notes cannot exceed 500 characters.")]
	string? Notes,

	[MaxLength(10, ErrorMessage = "An entry can have at most 10 labels.")]
	[ItemMaxLength(30, ErrorMessage = "A label cannot exceed 30 characters.")]
	List<string>? Labels = null,

	bool IsDone = true);

public record HabitResponse(
	int Id,
	string Name,
	string? Description,
	TrackingType TrackingType,
	decimal? TargetValue,
	string? TargetUnit,
	bool IsActive,
	DateTime CreatedAt,
	GoalDirection GoalDirection,
	int? WeeklyGoalDays,
	bool UsesLabels,
	// The position in lists and in the month view, 0 first. Set with PUT /api/habits/order.
	int SortOrder,
	// The habit is filled in from the workouts; it is always first, and its entries cannot be changed.
	bool LinkedToWorkouts);

// All habit ids in the new order. Habits that are not in the list keep their order, after the listed ones.
public record ReorderHabitsRequest(
	[Required]
	List<int> HabitIds);

public record HabitEntryResponse(
	int Id,
	int HabitId,
	DateOnly CompletedAt,
	decimal? ActualValue,
	string? Notes,
	IReadOnlyList<string> Labels,
	bool IsDone);

// Weeks are judged with HabitWeek.Evaluate, the same rules as the summary rows of the month view.
// A habit without a goal has 0 in all week fields.
public record HabitStatsResponse(
	int HabitId,
	string HabitName,
	// Done entries (Binary) or entries (Quantified), all time.
	int TotalCompletions,
	// Weeks on track in a row, up to the last finished week; the current week counts once it is on track.
	int CurrentWeekStreak,
	int LongestWeekStreak,
	// Of the last finished weeks since the habit started (at most 12): how many were on track, and how many were counted.
	int RecentWeeksOnTrack,
	int RecentWeeks,
	// Share of days, 0 to 100, that met the day's part of the goal: a value within the target (Quantified),
	// done (Binary "at least" or without a goal), or marked not done (Binary "at most"). Counts only days since
	// the habit started; today counts once it has an entry.
	double GoalRateLast7Days,
	double GoalRateLast30Days,
	bool CompletedToday,
	// The entry for "today" (done or not done), or null; the client needs its id to change or undo it.
	HabitEntryResponse? TodayEntry);
