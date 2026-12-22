using TheEverythingApp.Contracts.Features.Habits;

namespace TheEverythingApp.Application.Features.Habits;

public interface IHabitService
{
	Task<IEnumerable<HabitResponse>> GetAllAsync(bool includeInactive = false);
	Task<HabitResponse?> GetByIdAsync(int id);
	Task<HabitResponse> CreateAsync(CreateHabitRequest request);
	Task<HabitResponse?> UpdateAsync(int id, UpdateHabitRequest request);
	Task<bool> DeleteAsync(int id);

	// Returns null when the habit does not exist. Throws InvalidOperationException when the date already has an entry.
	Task<HabitEntryResponse?> LogEntryAsync(int habitId, LogEntryRequest request);
	Task<bool> DeleteEntryAsync(int habitId, int entryId);
	Task<IEnumerable<HabitEntryResponse>> GetEntriesAsync(int habitId, DateOnly? from = null, DateOnly? to = null);

	Task<HabitStatsResponse?> GetStatsAsync(int habitId, DateOnly? today = null);
	Task<IEnumerable<HabitStatsResponse>> GetAllStatsAsync(bool includeInactive = false, DateOnly? today = null);
}
