using TheEverythingApp.Contracts.Features.Todos;

namespace TheEverythingApp.Application.Features.Todos;

public interface ITodoService
{
	// The methods that list to-dos first delete those archived more than TodoResponse.ArchivedDaysKept days ago.
	// Open and completed to-dos that are not archived.
	Task<IEnumerable<TodoResponse>> GetAllAsync();
	Task<IEnumerable<TodoResponse>> GetArchivedAsync();
	Task<TodoResponse?> GetByIdAsync(int id);
	Task<TodoResponse> CreateAsync(CreateTodoRequest request);
	Task<TodoResponse?> UpdateAsync(int id, UpdateTodoRequest request);
	Task<TodoResponse?> SetCompletedAsync(int id, bool completed);
	Task<TodoResponse?> SetArchivedAsync(int id, bool archived);
	// Archives every completed to-do that is not archived yet; returns how many.
	Task<int> ArchiveCompletedAsync();
	Task<bool> DeleteAsync(int id);
}
