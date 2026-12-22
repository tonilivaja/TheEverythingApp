namespace TheEverythingApp.Application.Features.Workouts;

public class Workout
{
	public int Id { get; private set; }
	public DateOnly Date { get; set; }
	public int WorkoutTypeId { get; set; }
	public WorkoutType WorkoutType { get; set; } = null!;
	public int? DurationMinutes { get; set; }
	public string? Notes { get; set; }
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
