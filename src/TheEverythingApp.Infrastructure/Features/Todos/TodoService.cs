using Microsoft.EntityFrameworkCore;
using TheEverythingApp.Application.Features.Todos;
using TheEverythingApp.Contracts.Features.Todos;
using TheEverythingApp.Infrastructure.Persistence;

namespace TheEverythingApp.Infrastructure.Features.Todos;

public class TodoService : ITodoService
{
	private readonly AppDbContext _context;

	public TodoService(AppDbContext context)
	{
		_context = context;
	}

	// Open to-dos first: by deadline (none last), then by priority, then oldest first.
	// Completed ones after them, the last completed first. Priority is stored as text, so it is sorted here, not in SQL.
	public async Task<IEnumerable<TodoResponse>> GetAllAsync()
	{
		await DeleteExpiredAsync();

		var todos = await _context.TodoItems
			.AsNoTracking()
			.Where(t => t.ArchivedAt == null)
			.ToListAsync();

		return todos
			.OrderBy(t => t.IsCompleted)
			.ThenByDescending(t => t.CompletedAt)
			.ThenBy(t => t.DueDate is null)
			.ThenBy(t => t.DueDate)
			.ThenByDescending(t => t.Priority)
			.ThenBy(t => t.CreatedAt)
			.Select(ToResponse)
			.ToList();
	}

	public async Task<IEnumerable<TodoResponse>> GetArchivedAsync()
	{
		await DeleteExpiredAsync();

		return await _context.TodoItems
			.AsNoTracking()
			.Where(t => t.ArchivedAt != null)
			.OrderByDescending(t => t.ArchivedAt)
			.Select(t => ToResponse(t))
			.ToListAsync();
	}

	public async Task<TodoResponse?> GetByIdAsync(int id)
	{
		var todo = await _context.TodoItems.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id);
		return todo is null ? null : ToResponse(todo);
	}

	public async Task<TodoResponse> CreateAsync(CreateTodoRequest request)
	{
		var todo = new TodoItem
		{
			Title = request.Title.Trim(),
			Notes = NormalizeNotes(request.Notes),
			Priority = request.Priority,
			DueDate = request.DueDate
		};

		_context.TodoItems.Add(todo);
		await _context.SaveChangesAsync();
		return ToResponse(todo);
	}

	public async Task<TodoResponse?> UpdateAsync(int id, UpdateTodoRequest request)
	{
		var todo = await _context.TodoItems.FindAsync(id);
		if (todo is null)
			return null;

		todo.Title = request.Title.Trim();
		todo.Notes = NormalizeNotes(request.Notes);
		todo.Priority = request.Priority;
		todo.DueDate = request.DueDate;

		await _context.SaveChangesAsync();
		return ToResponse(todo);
	}

	public async Task<TodoResponse?> SetCompletedAsync(int id, bool completed)
	{
		var todo = await _context.TodoItems.FindAsync(id);
		if (todo is null)
			return null;

		// Completing a completed to-do again keeps the first completion time.
		if (todo.IsCompleted != completed)
		{
			todo.IsCompleted = completed;
			todo.CompletedAt = completed ? DateTime.UtcNow : null;
			await _context.SaveChangesAsync();
		}
		return ToResponse(todo);
	}

	public async Task<TodoResponse?> SetArchivedAsync(int id, bool archived)
	{
		var todo = await _context.TodoItems.FindAsync(id);
		if (todo is null)
			return null;

		if (archived != (todo.ArchivedAt is not null))
		{
			todo.ArchivedAt = archived ? DateTime.UtcNow : null;
			await _context.SaveChangesAsync();
		}
		return ToResponse(todo);
	}

	public Task<int> ArchiveCompletedAsync()
	{
		var now = DateTime.UtcNow;
		return _context.TodoItems
			.Where(t => t.IsCompleted && t.ArchivedAt == null)
			.ExecuteUpdateAsync(setters => setters.SetProperty(t => t.ArchivedAt, now));
	}

	public async Task<bool> DeleteAsync(int id)
	{
		var deleted = await _context.TodoItems.Where(t => t.Id == id).ExecuteDeleteAsync();
		return deleted > 0;
	}

	// There is no background job (the app scales to zero), so expired to-dos are deleted when a list is read.
	private Task DeleteExpiredAsync()
	{
		var cutoff = DateTime.UtcNow.AddDays(-TodoResponse.ArchivedDaysKept);
		return _context.TodoItems
			.Where(t => t.ArchivedAt != null && t.ArchivedAt < cutoff)
			.ExecuteDeleteAsync();
	}

	private static string? NormalizeNotes(string? notes) =>
		string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();

	private static TodoResponse ToResponse(TodoItem t) =>
		new(t.Id, t.Title, t.Notes, t.Priority, t.DueDate, t.IsCompleted, t.CompletedAt, t.ArchivedAt, t.CreatedAt);
}
