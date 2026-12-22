using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using TheEverythingApp.Contracts.Common;
using TheEverythingApp.Contracts.Features.Habits;

namespace TheEverythingApp.Contracts.Features.Data;

// The export file (GET /api/data/export) and the body of an import. The file has no database ids: on import,
// habits are matched by name. Enums are written as text, so the file stays readable and does not depend on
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
	List<ExportHabit> Habits)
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
	List<ExportEntry> Entries);

public record ExportEntry(
	DateOnly Date,
	decimal? ActualValue,

	[MaxLength(500, ErrorMessage = "Notes cannot exceed 500 characters.")]
	string? Notes,

	[MaxLength(10, ErrorMessage = "An entry can have at most 10 labels.")]
	[ItemMaxLength(30, ErrorMessage = "A label cannot exceed 30 characters.")]
	List<string>? Labels,

	bool IsDone);

public record ImportRequest(
	[Required]
	DataExport Data,
	// Only entries from From to To (both included) are imported; null means no limit on that side.
	DateOnly? From,
	DateOnly? To,
	// True: an entry in the file replaces an existing entry of the same habit on the same date.
	// False: existing entries are kept and those in the file are skipped.
	bool ReplaceExisting);

public record ImportResult(
	int HabitsCreated,
	int EntriesCreated,
	int EntriesReplaced,
	// Entries skipped because the date already had an entry (ReplaceExisting false).
	int EntriesSkipped,
	// Habits in the file whose name matches an existing habit with a different tracking type; their entries are not imported.
	IReadOnlyList<string> HabitsWithOtherType);
