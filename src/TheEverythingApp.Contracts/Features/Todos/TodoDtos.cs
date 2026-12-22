using System.ComponentModel.DataAnnotations;

namespace TheEverythingApp.Contracts.Features.Todos;

public record CreateTodoRequest(
	[Required]
	[MaxLength(200, ErrorMessage = "A title cannot exceed 200 characters.")]
	string Title,

	[MaxLength(1000, ErrorMessage = "Notes cannot exceed 1000 characters.")]
	string? Notes,

	TodoPriority Priority = TodoPriority.Medium,

	// The user's local date; null means no deadline.
	DateOnly? DueDate = null);

// Completing and archiving have their own endpoints.
public record UpdateTodoRequest(
	[Required]
	[MaxLength(200, ErrorMessage = "A title cannot exceed 200 characters.")]
	string Title,

	[MaxLength(1000, ErrorMessage = "Notes cannot exceed 1000 characters.")]
	string? Notes,

	TodoPriority Priority = TodoPriority.Medium,

	DateOnly? DueDate = null);

public record TodoResponse(
	int Id,
	string Title,
	string? Notes,
	TodoPriority Priority,
	DateOnly? DueDate,
	bool IsCompleted,
	DateTime? CompletedAt,
	// Set while the to-do is archived. It is deleted when it has been archived for more than ArchivedDaysKept days.
	DateTime? ArchivedAt,
	DateTime CreatedAt)
{
	public const int ArchivedDaysKept = 7;
}

public record ArchiveCompletedResponse(int Archived);
