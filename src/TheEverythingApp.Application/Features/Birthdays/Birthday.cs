namespace TheEverythingApp.Application.Features.Birthdays;

public class Birthday
{
	public int Id { get; private set; }
	public string Name { get; set; } = string.Empty;
	public int Month { get; set; }
	public int Day { get; set; }
	// The birth year; null when it is not known.
	public int? Year { get; set; }
	public string? Notes { get; set; }
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
