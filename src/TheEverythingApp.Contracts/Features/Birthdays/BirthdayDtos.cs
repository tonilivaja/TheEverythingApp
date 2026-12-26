using System.ComponentModel.DataAnnotations;

namespace TheEverythingApp.Contracts.Features.Birthdays;

// The date must exist (BirthdayCalendar.Exists); 29 February is allowed without a year or with a leap year.
public record CreateBirthdayRequest(
	[Required]
	[MinLength(2, ErrorMessage = "A name must be at least 2 characters.")]
	[MaxLength(50, ErrorMessage = "A name cannot exceed 50 characters.")]
	string Name,

	[Range(1, 12, ErrorMessage = "A month must be between 1 and 12.")]
	int Month,

	[Range(1, 31, ErrorMessage = "A day must be between 1 and 31.")]
	int Day,

	// The birth year; null when it is not known. It cannot be in the future.
	[Range(BirthdayCalendar.MinYear, 9999, ErrorMessage = "A year must be 1900 or later.")]
	int? Year,

	[MaxLength(500, ErrorMessage = "Notes cannot exceed 500 characters.")]
	string? Notes);

public record UpdateBirthdayRequest(
	[Required]
	[MinLength(2, ErrorMessage = "A name must be at least 2 characters.")]
	[MaxLength(50, ErrorMessage = "A name cannot exceed 50 characters.")]
	string Name,

	[Range(1, 12, ErrorMessage = "A month must be between 1 and 12.")]
	int Month,

	[Range(1, 31, ErrorMessage = "A day must be between 1 and 31.")]
	int Day,

	[Range(BirthdayCalendar.MinYear, 9999, ErrorMessage = "A year must be 1900 or later.")]
	int? Year,

	[MaxLength(500, ErrorMessage = "Notes cannot exceed 500 characters.")]
	string? Notes);

// The next birthday and the age depend on the user's local date, so the client computes them with BirthdayCalendar.
public record BirthdayResponse(
	int Id,
	string Name,
	int Month,
	int Day,
	int? Year,
	string? Notes,
	DateTime CreatedAt);
