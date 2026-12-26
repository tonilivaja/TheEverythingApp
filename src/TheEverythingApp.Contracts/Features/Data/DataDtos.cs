using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using TheEverythingApp.Contracts.Common;
using TheEverythingApp.Contracts.Features.Birthdays;
using TheEverythingApp.Contracts.Features.Body;
using TheEverythingApp.Contracts.Features.Habits;
using TheEverythingApp.Contracts.Features.Todos;
using TheEverythingApp.Contracts.Features.Workouts;

namespace TheEverythingApp.Contracts.Features.Data;

// The export file (GET /api/data/export) and the body of an import. The file has no database ids: on import,
// habits and workout types are matched by name, to-dos by title and creation time, workouts by type, date and creation time,
// birthdays by name, day and month. Enums are written as text, so the file stays readable and does not depend on
// the order of the enum values.
public record DataExport(
	// Raised when the format changes in a way that older files cannot be read with.
	[Range(1, 1, ErrorMessage = "This file has an unknown format version.")]
	int FormatVersion,
	DateTime ExportedAt,
	// The date range of the exported entries; null means no limit on that side.
	DateOnly? From,
	DateOnly? To,
	[Required]
	List<ExportHabit> Habits,
	// All to-dos, archived ones included; the date range does not apply to them. Null in files exported before to-dos existed.
	List<ExportTodo>? Todos = null,
	// All workout types. Null in files exported before workouts existed.
	List<ExportWorkoutType>? WorkoutTypes = null,
	// The workouts from From to To. Null in files exported before workouts existed.
	List<ExportWorkout>? Workouts = null,
	// All body measures, each with its measurements from From to To. Null in files exported before the body log existed.
	List<ExportBodyMeasure>? BodyMeasures = null,
	// All birthdays; the date range does not apply to them. Null in files exported before birthdays existed.
	List<ExportBirthday>? Birthdays = null)
{
	public const int CurrentFormatVersion = 1;
}

public record ExportHabit(
	[Required]
	[MinLength(2, ErrorMessage = "A habit name must be at least 2 characters.")]
	[MaxLength(25, ErrorMessage = "A habit name cannot exceed 25 characters.")]
	string Name,

	[MaxLength(50, ErrorMessage = "A description cannot exceed 50 characters.")]
	string? Description,

	[property: JsonConverter(typeof(JsonStringEnumConverter<TrackingType>))]
	TrackingType TrackingType,

	decimal? TargetValue,

	[MaxLength(10, ErrorMessage = "A unit cannot exceed 10 characters.")]
	string? TargetUnit,

	bool IsActive,
	DateTime CreatedAt,

	[property: JsonConverter(typeof(JsonStringEnumConverter<GoalDirection>))]
	GoalDirection GoalDirection,

	[Range(1, 7, ErrorMessage = "A weekly goal must be between 1 and 7 days.")]
	int? WeeklyGoalDays,

	bool UsesLabels,

	[Required]
	List<ExportEntry> Entries,

	// The habit is filled in from the workouts; it has no entries in the file.
	bool LinkedToWorkouts = false);

public record ExportEntry(
	DateOnly Date,
	decimal? ActualValue,

	[MaxLength(500, ErrorMessage = "Notes cannot exceed 500 characters.")]
	string? Notes,

	[MaxLength(10, ErrorMessage = "An entry can have at most 10 labels.")]
	[ItemMaxLength(30, ErrorMessage = "A label cannot exceed 30 characters.")]
	List<string>? Labels,

	bool IsDone);

public record ExportTodo(
	[Required]
	[MaxLength(200, ErrorMessage = "A to-do title cannot exceed 200 characters.")]
	string Title,

	[MaxLength(1000, ErrorMessage = "To-do notes cannot exceed 1000 characters.")]
	string? Notes,

	[property: JsonConverter(typeof(JsonStringEnumConverter<TodoPriority>))]
	TodoPriority Priority,

	DateOnly? DueDate,
	bool IsCompleted,
	DateTime? CompletedAt,
	DateTime? ArchivedAt,
	DateTime CreatedAt);

public record ExportWorkoutType(
	[Required]
	[MinLength(2, ErrorMessage = "A workout type name must be at least 2 characters.")]
	[MaxLength(40, ErrorMessage = "A workout type name cannot exceed 40 characters.")]
	string Name,

	[property: JsonConverter(typeof(JsonStringEnumConverter<WorkoutKind>))]
	WorkoutKind Kind,

	// The names of the MuscleGroup values ("UpperBack"). A converter on the property cannot write the items of a
	// list as text, so they are strings here; unknown names are ignored on import.
	[Required]
	List<string> MuscleGroups,

	bool IsActive,
	DateTime CreatedAt);

public record ExportWorkout(
	DateOnly Date,

	// The name of a workout type in the file or in the app.
	[Required]
	string WorkoutType,

	[Range(1, 1440, ErrorMessage = "A workout duration must be between 1 and 1440 minutes.")]
	int? DurationMinutes,

	[MaxLength(500, ErrorMessage = "Workout notes cannot exceed 500 characters.")]
	string? Notes,

	DateTime CreatedAt);

public record ExportBodyMeasure(
	[Required]
	[MinLength(2, ErrorMessage = "A measure name must be at least 2 characters.")]
	[MaxLength(30, ErrorMessage = "A measure name cannot exceed 30 characters.")]
	string Name,

	[Required]
	[MaxLength(10, ErrorMessage = "A measure unit cannot exceed 10 characters.")]
	string Unit,

	[property: JsonConverter(typeof(JsonStringEnumConverter<BodyGoal>))]
	BodyGoal Goal,

	[Range(0.01, 99999.99, ErrorMessage = "A measure target must be between 0.01 and 99,999.99.")]
	decimal? TargetValue,

	bool IsActive,
	DateTime CreatedAt,

	[Required]
	List<ExportBodyMeasurement> Measurements);

public record ExportBodyMeasurement(
	DateOnly Date,

	[Range(0.01, 99999.99, ErrorMessage = "A measurement must be between 0.01 and 99,999.99.")]
	decimal Value,

	[MaxLength(200, ErrorMessage = "Measurement notes cannot exceed 200 characters.")]
	string? Notes,

	DateTime CreatedAt);

public record ExportBirthday(
	[Required]
	[MinLength(2, ErrorMessage = "A birthday name must be at least 2 characters.")]
	[MaxLength(50, ErrorMessage = "A birthday name cannot exceed 50 characters.")]
	string Name,

	[Range(1, 12, ErrorMessage = "A birthday month must be between 1 and 12.")]
	int Month,

	[Range(1, 31, ErrorMessage = "A birthday day must be between 1 and 31.")]
	int Day,

	[Range(BirthdayCalendar.MinYear, 9999, ErrorMessage = "A birth year must be 1900 or later.")]
	int? Year,

	[MaxLength(500, ErrorMessage = "Birthday notes cannot exceed 500 characters.")]
	string? Notes,

	DateTime CreatedAt);

public record ImportRequest(
	[Required]
	DataExport Data,
	// Only entries and workouts from From to To (both included) are imported; null means no limit on that side.
	// To-dos, workout types, body measures and birthdays are always all imported.
	DateOnly? From,
	DateOnly? To,
	// True: an entry in the file replaces an existing entry of the same habit on the same date, and a to-do, a
	// workout or a birthday replaces the existing one it matches.
	// False: existing entries and to-dos are kept and those in the file are skipped.
	bool ReplaceExisting);

public record ImportResult(
	int HabitsCreated,
	int EntriesCreated,
	int EntriesReplaced,
	// Entries skipped because the date already had an entry (ReplaceExisting false).
	int EntriesSkipped,
	// Habits in the file whose name matches an existing habit with a different tracking type; their entries are not imported.
	IReadOnlyList<string> HabitsWithOtherType,
	int TodosCreated,
	int TodosReplaced,
	int TodosSkipped,
	int WorkoutTypesCreated,
	int WorkoutsCreated,
	int WorkoutsReplaced,
	// Workouts that already exist (ReplaceExisting false), or whose type is neither in the file nor in the app.
	int WorkoutsSkipped,
	int BodyMeasuresCreated = 0,
	int BodyMeasurementsCreated = 0,
	int BodyMeasurementsReplaced = 0,
	// Measurements on a date that already has one for the same measure (ReplaceExisting false).
	int BodyMeasurementsSkipped = 0,
	int BirthdaysCreated = 0,
	int BirthdaysReplaced = 0,
	// Birthdays that already exist (ReplaceExisting false), or whose date does not exist, such as 29 February 2027.
	int BirthdaysSkipped = 0);
