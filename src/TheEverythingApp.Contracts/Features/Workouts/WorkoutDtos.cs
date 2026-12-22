using System.ComponentModel.DataAnnotations;

namespace TheEverythingApp.Contracts.Features.Workouts;

// ── WORKOUT TYPES ──────────────────────────────────────────────────────────

public record CreateWorkoutTypeRequest(
	[Required]
	[MinLength(2, ErrorMessage = "Name must be at least 2 characters.")]
	[MaxLength(40, ErrorMessage = "Name cannot exceed 40 characters.")]
	string Name,

	WorkoutKind Kind,

	// Duplicates are removed. Can be empty, for example for cardio.
	List<MuscleGroup>? MuscleGroups = null);

public record UpdateWorkoutTypeRequest(
	[Required]
	[MinLength(2, ErrorMessage = "Name must be at least 2 characters.")]
	[MaxLength(40, ErrorMessage = "Name cannot exceed 40 characters.")]
	string Name,

	WorkoutKind Kind,

	List<MuscleGroup>? MuscleGroups,

	bool IsActive);

public record WorkoutTypeResponse(
	int Id,
	string Name,
	WorkoutKind Kind,
	// In the order of the MuscleGroup enum.
	IReadOnlyList<MuscleGroup> MuscleGroups,
	bool IsActive,
	DateTime CreatedAt,
	// All workouts of this type; a type with workouts cannot be deleted.
	int WorkoutCount);

// ── WORKOUTS ───────────────────────────────────────────────────────────────

public record LogWorkoutRequest(
	// The user's local date.
	[Required]
	DateOnly Date,

	[Range(1, int.MaxValue, ErrorMessage = "Choose a workout type.")]
	int WorkoutTypeId,

	[Range(1, 1440, ErrorMessage = "Duration must be between 1 and 1440 minutes.")]
	int? DurationMinutes = null,

	[MaxLength(500, ErrorMessage = "Notes cannot exceed 500 characters.")]
	string? Notes = null);

public record UpdateWorkoutRequest(
	[Required]
	DateOnly Date,

	[Range(1, int.MaxValue, ErrorMessage = "Choose a workout type.")]
	int WorkoutTypeId,

	[Range(1, 1440, ErrorMessage = "Duration must be between 1 and 1440 minutes.")]
	int? DurationMinutes = null,

	[MaxLength(500, ErrorMessage = "Notes cannot exceed 500 characters.")]
	string? Notes = null);

// The type's name, kind and muscle groups are the current ones of the type.
public record WorkoutResponse(
	int Id,
	DateOnly Date,
	int WorkoutTypeId,
	string WorkoutTypeName,
	WorkoutKind Kind,
	IReadOnlyList<MuscleGroup> MuscleGroups,
	int? DurationMinutes,
	string? Notes,
	DateTime CreatedAt);

// ── STATISTICS ─────────────────────────────────────────────────────────────

// Counts for the workouts in a period (and of one type, when the request names one).
public record WorkoutStatsResponse(
	int Workouts,
	int DaysWithWorkout,
	// The sum of the workouts that have a duration.
	int TotalMinutes,
	// The first workout in the period, or null when there is none. A client needs it to compute the
	// average per week for a period without a start date.
	DateOnly? FirstDate,
	// Types with at least one workout, most workouts first.
	IReadOnlyList<WorkoutTypeCount> ByType,
	// All kinds, also those with 0.
	IReadOnlyList<WorkoutKindCount> ByKind,
	// All muscle groups, also those with 0: how many workouts trained each one.
	IReadOnlyList<MuscleGroupCount> ByMuscleGroup);

public record WorkoutTypeCount(int WorkoutTypeId, string Name, WorkoutKind Kind, int Workouts, int Minutes);

public record WorkoutKindCount(WorkoutKind Kind, int Workouts);

public record MuscleGroupCount(MuscleGroup MuscleGroup, int Workouts);
