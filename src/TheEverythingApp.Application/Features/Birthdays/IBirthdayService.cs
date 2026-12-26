using TheEverythingApp.Contracts.Features.Birthdays;

namespace TheEverythingApp.Application.Features.Birthdays;

public interface IBirthdayService
{
	// Sorted by month, day and name.
	Task<IEnumerable<BirthdayResponse>> GetAllAsync();
	Task<BirthdayResponse?> GetByIdAsync(int id);
	// Create and Update throw RuleViolationException when the date does not exist or the year is in the future.
	Task<BirthdayResponse> CreateAsync(CreateBirthdayRequest request);
	Task<BirthdayResponse?> UpdateAsync(int id, UpdateBirthdayRequest request);
	Task<bool> DeleteAsync(int id);
}
