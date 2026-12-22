using TheEverythingApp.Contracts.Features.Workouts;

namespace TheEverythingApp.Application.Features.Workouts;

public interface IWorkoutService
{
	// ── Types ──
	Task<IEnumerable<WorkoutTypeResponse>> GetTypesAsync(bool includeInactive);
	Task<WorkoutTypeResponse?> GetTypeAsync(int id);
	// Throws InvalidOperationException when another type has the same name (ignoring case).
	Task<WorkoutTypeResponse> CreateTypeAsync(CreateWorkoutTypeRequest request);
	// Null when the type does not exist. Throws InvalidOperationException when another type has the same name.
	Task<WorkoutTypeResponse?> UpdateTypeAsync(int id, UpdateWorkoutTypeRequest request);
	// False when the type does not exist. Throws InvalidOperationException when the type has workouts.
	Task<bool> DeleteTypeAsync(int id);

	// ── Workouts ──
	// Newest first; both dates included, null means no limit.
	Task<IEnumerable<WorkoutResponse>> GetWorkoutsAsync(DateOnly? from, DateOnly? to, int? workoutTypeId);
	Task<WorkoutResponse?> GetWorkoutAsync(int id);
	// Throws InvalidOperationException when the workout type does not exist.
	Task<WorkoutResponse> LogWorkoutAsync(LogWorkoutRequest request);
	// Null when the workout does not exist. Throws InvalidOperationException when the workout type does not exist.
	Task<WorkoutResponse?> UpdateWorkoutAsync(int id, UpdateWorkoutRequest request);
	Task<bool> DeleteWorkoutAsync(int id);

	Task<WorkoutStatsResponse> GetStatsAsync(DateOnly? from, DateOnly? to, int? workoutTypeId);
}
