using TheEverythingApp.Contracts.Features.Habits;

namespace TheEverythingApp.Application.Features.Habits;

public interface IHabitService
{
	Task<IEnumerable<HabitResponse>> GetAllAsync(bool includeInactive = false);
	Task<HabitResponse?> GetByIdAsync(int id);
	// Throws InvalidOperationException when LinkedToWorkouts is set and another habit already has it.
	Task<HabitResponse> CreateAsync(CreateHabitRequest request);
	Task<HabitResponse?> UpdateAsync(int id, UpdateHabitRequest request);
	Task<bool> DeleteAsync(int id);
	Task ReorderAsync(IReadOnlyList<int> habitIds);

	// The three methods below throw InvalidOperationException for the habit linked to workouts: its entries come from the workouts.
	// Returns null when the habit does not exist. Throws InvalidOperationException when the date already has an entry.
	Task<HabitEntryResponse?> LogEntryAsync(int habitId, LogEntryRequest request);
	// Returns null when the habit or the entry does not exist.
	Task<HabitEntryResponse?> UpdateEntryAsync(int habitId, int entryId, UpdateEntryRequest request);
	Task<bool> DeleteEntryAsync(int habitId, int entryId);
	// For the habit linked to workouts, the entries are made from the workouts (see WorkoutEntriesAsync); 'today'
	// decides up to which day a day without a workout counts as not done.
	Task<IEnumerable<HabitEntryResponse>> GetEntriesAsync(int habitId, DateOnly? from = null, DateOnly? to = null, DateOnly? today = null);
	Task<IEnumerable<HabitEntryResponse>> GetAllEntriesAsync(DateOnly from, DateOnly to, DateOnly? today = null);
	// Labels used in the habit's entries, most used first. Null when the habit does not exist.
	Task<IEnumerable<string>?> GetLabelsAsync(int habitId);

	Task<HabitStatsResponse?> GetStatsAsync(int habitId, DateOnly? today = null);
	Task<IEnumerable<HabitStatsResponse>> GetAllStatsAsync(bool includeInactive = false, DateOnly? today = null);
}
