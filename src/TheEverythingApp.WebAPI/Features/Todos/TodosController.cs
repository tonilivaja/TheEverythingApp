using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheEverythingApp.Application.Features.Todos;
using TheEverythingApp.Contracts.Features.Todos;

namespace TheEverythingApp.WebAPI.Features.Todos;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class TodosController : ControllerBase
{
	private readonly ITodoService _todoService;

	public TodosController(ITodoService todoService)
	{
		_todoService = todoService;
	}

	// ── CRUD ─────────────────────────────────────────────────────────────────

	// Open and completed to-dos that are not archived.
	[HttpGet]
	public async Task<IActionResult> GetAll()
	{
		var todos = await _todoService.GetAllAsync();
		return Ok(todos);
	}

	[HttpGet("archived")]
	public async Task<IActionResult> GetArchived()
	{
		var todos = await _todoService.GetArchivedAsync();
		return Ok(todos);
	}

	[HttpGet("{id:int}")]
	public async Task<IActionResult> GetById(int id)
	{
		var todo = await _todoService.GetByIdAsync(id);
		return todo is null ? NotFound() : Ok(todo);
	}

	[HttpPost]
	public async Task<IActionResult> Create(CreateTodoRequest request)
	{
		var todo = await _todoService.CreateAsync(request);
		return CreatedAtAction(nameof(GetById), new { id = todo.Id }, todo);
	}

	[HttpPut("{id:int}")]
	public async Task<IActionResult> Update(int id, UpdateTodoRequest request)
	{
		var todo = await _todoService.UpdateAsync(id, request);
		return todo is null ? NotFound() : Ok(todo);
	}

	[HttpDelete("{id:int}")]
	public async Task<IActionResult> Delete(int id)
	{
		var deleted = await _todoService.DeleteAsync(id);
		return deleted ? NoContent() : NotFound();
	}

	// ── STATE ─────────────────────────────────────────────────────────────────

	[HttpPost("{id:int}/complete")]
	public Task<IActionResult> Complete(int id) => SetCompletedAsync(id, true);

	[HttpPost("{id:int}/reopen")]
	public Task<IActionResult> Reopen(int id) => SetCompletedAsync(id, false);

	[HttpPost("{id:int}/archive")]
	public Task<IActionResult> Archive(int id) => SetArchivedAsync(id, true);

	[HttpPost("{id:int}/restore")]
	public Task<IActionResult> Restore(int id) => SetArchivedAsync(id, false);

	[HttpPost("archive-completed")]
	public async Task<IActionResult> ArchiveCompleted()
	{
		var archived = await _todoService.ArchiveCompletedAsync();
		return Ok(new ArchiveCompletedResponse(archived));
	}

	private async Task<IActionResult> SetCompletedAsync(int id, bool completed)
	{
		var todo = await _todoService.SetCompletedAsync(id, completed);
		return todo is null ? NotFound() : Ok(todo);
	}

	private async Task<IActionResult> SetArchivedAsync(int id, bool archived)
	{
		var todo = await _todoService.SetArchivedAsync(id, archived);
		return todo is null ? NotFound() : Ok(todo);
	}
}
