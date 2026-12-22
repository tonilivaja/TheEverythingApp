using TheEverythingApp.Contracts.Features.Workouts;

namespace TheEverythingApp.Application.Features.Workouts;

public class WorkoutType
{
	public int Id { get; private set; }
	public string Name { get; set; } = string.Empty;
	public WorkoutKind Kind { get; set; }
	public List<MuscleGroup> MuscleGroups { get; set; } = [];
	public bool IsActive { get; set; } = true;
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

	public ICollection<Workout> Workouts { get; set; } = [];
}
