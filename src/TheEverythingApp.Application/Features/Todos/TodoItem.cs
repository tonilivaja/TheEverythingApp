using TheEverythingApp.Contracts.Features.Todos;

namespace TheEverythingApp.Application.Features.Todos;

public class TodoItem
{
	public int Id { get; private set; }
	public string Title { get; set; } = string.Empty;
	public string? Notes { get; set; }
	public TodoPriority Priority { get; set; } = TodoPriority.Medium;
	public DateOnly? DueDate { get; set; }
	public bool IsCompleted { get; set; }
	public DateTime? CompletedAt { get; set; }
	public DateTime? ArchivedAt { get; set; }
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
