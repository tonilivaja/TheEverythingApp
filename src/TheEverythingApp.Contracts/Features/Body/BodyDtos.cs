using System.ComponentModel.DataAnnotations;

namespace TheEverythingApp.Contracts.Features.Body;

// The direction the user wants a measure to move. It decides whether a change is shown green or red.
public enum BodyGoal
{
	None,
	Decrease,
	Increase
}

// ── MEASURES ───────────────────────────────────────────────────────────────
// A measure is something the user measures, for example "Weight" in kg or "Waist" in cm. The user creates them;
// there is no fixed list.

public record CreateBodyMeasureRequest(
	[Required]
	[MinLength(2, ErrorMessage = "Name must be at least 2 characters.")]
	[MaxLength(30, ErrorMessage = "Name cannot exceed 30 characters.")]
	string Name,

	[Required(ErrorMessage = "Enter a unit, for example kg or cm.")]
	[MaxLength(10, ErrorMessage = "Unit cannot exceed 10 characters.")]
	string Unit,

	BodyGoal Goal = BodyGoal.None,

	// Only with a goal; ignored and stored as null for BodyGoal.None.
	[Range(0.01, 99999.99, ErrorMessage = "Target must be between 0.01 and 99,999.99.")]
	decimal? TargetValue = null);

public record UpdateBodyMeasureRequest(
	[Required]
	[MinLength(2, ErrorMessage = "Name must be at least 2 characters.")]
	[MaxLength(30, ErrorMessage = "Name cannot exceed 30 characters.")]
	string Name,

	[Required(ErrorMessage = "Enter a unit, for example kg or cm.")]
	[MaxLength(10, ErrorMessage = "Unit cannot exceed 10 characters.")]
	string Unit,

	BodyGoal Goal,

	[Range(0.01, 99999.99, ErrorMessage = "Target must be between 0.01 and 99,999.99.")]
	decimal? TargetValue,

	bool IsActive);

public record BodyMeasureResponse(
	int Id,
	string Name,
	string Unit,
	BodyGoal Goal,
	decimal? TargetValue,
	bool IsActive,
	DateTime CreatedAt,
	int MeasurementCount);

// ── MEASUREMENTS ───────────────────────────────────────────────────────────

// Several measures measured on the same day. A measure that already has a measurement on that date gets the new
// value (and notes) instead of a second measurement.
public record LogMeasurementsRequest(
	// The user's local date.
	[Required]
	DateOnly Date,

	[Required]
	[MinLength(1, ErrorMessage = "Enter at least one value.")]
	List<MeasurementValue> Values);

public record MeasurementValue(
	[Range(1, int.MaxValue, ErrorMessage = "Choose a measure.")]
	int MeasureId,

	[Range(0.01, 99999.99, ErrorMessage = "A value must be between 0.01 and 99,999.99.")]
	decimal Value,

	[MaxLength(200, ErrorMessage = "Notes cannot exceed 200 characters.")]
	string? Notes = null);

public record UpdateMeasurementRequest(
	[Required]
	DateOnly Date,

	[Range(0.01, 99999.99, ErrorMessage = "A value must be between 0.01 and 99,999.99.")]
	decimal Value,

	[MaxLength(200, ErrorMessage = "Notes cannot exceed 200 characters.")]
	string? Notes = null);

public record BodyMeasurementResponse(
	int Id,
	int MeasureId,
	DateOnly Date,
	decimal Value,
	string? Notes,
	DateTime CreatedAt);
