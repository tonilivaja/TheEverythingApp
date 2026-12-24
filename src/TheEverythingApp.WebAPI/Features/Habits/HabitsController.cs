using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheEverythingApp.Application.Common;
using TheEverythingApp.Application.Features.Habits;
using TheEverythingApp.Contracts.Features.Habits;

namespace TheEverythingApp.WebAPI.Features.Habits;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class HabitsController : ControllerBase
{
	private readonly IHabitService _habitService;

	public HabitsController(IHabitService habitService)
	{
		_habitService = habitService;
	}

	// ── CRUD ─────────────────────────────────────────────────────────────────

	[HttpGet]
	public async Task<IActionResult> GetAll([FromQuery] bool includeInactive = false)
	{
		var habits = await _habitService.GetAllAsync(includeInactive);
		return Ok(habits);
	}

	[HttpGet("{id:int}")]
	public async Task<IActionResult> GetById(int id)
	{
		var habit = await _habitService.GetByIdAsync(id);
		return habit is null ? NotFound() : Ok(habit);
	}

	[HttpPost]
	public async Task<IActionResult> Create(CreateHabitRequest request)
	{
		try
		{
			var habit = await _habitService.CreateAsync(request);
			return CreatedAtAction(nameof(GetById), new { id = habit.Id }, habit);
		}
		catch (RuleViolationException ex)
		{
			return Conflict(new { message = ex.Message });
		}
	}

	[HttpPut("{id:int}")]
	public async Task<IActionResult> Update(int id, UpdateHabitRequest request)
	{
		var habit = await _habitService.UpdateAsync(id, request);
		return habit is null ? NotFound() : Ok(habit);
	}

	[HttpPut("order")]
	public async Task<IActionResult> Reorder(ReorderHabitsRequest request)
	{
		await _habitService.ReorderAsync(request.HabitIds);
		return NoContent();
	}

	[HttpDelete("{id:int}")]
	public async Task<IActionResult> Delete(int id)
	{
		var deleted = await _habitService.DeleteAsync(id);
		return deleted ? NoContent() : NotFound();
	}

	// ── ENTRIES ───────────────────────────────────────────────────────────────

	[HttpPost("{id:int}/entries")]
	public async Task<IActionResult> LogEntry(int id, LogEntryRequest request)
	{
		try
		{
			var entry = await _habitService.LogEntryAsync(id, request);
			return entry is null ? NotFound() : CreatedAtAction(nameof(GetEntries), new { id }, entry);
		}
		catch (RuleViolationException ex)
		{
			return Conflict(new { message = ex.Message });
		}
	}

	[HttpPut("{id:int}/entries/{entryId:int}")]
	public async Task<IActionResult> UpdateEntry(int id, int entryId, UpdateEntryRequest request)
	{
		try
		{
			var entry = await _habitService.UpdateEntryAsync(id, entryId, request);
			return entry is null ? NotFound() : Ok(entry);
		}
		catch (RuleViolationException ex)
		{
			return Conflict(new { message = ex.Message });
		}
	}

	[HttpDelete("{id:int}/entries/{entryId:int}")]
	public async Task<IActionResult> DeleteEntry(int id, int entryId)
	{
		try
		{
			var deleted = await _habitService.DeleteEntryAsync(id, entryId);
			return deleted ? NoContent() : NotFound();
		}
		catch (RuleViolationException ex)
		{
			return Conflict(new { message = ex.Message });
		}
	}

	[HttpGet("{id:int}/entries")]
	public async Task<IActionResult> GetEntries(
		int id,
		[FromQuery] DateOnly? from = null,
		[FromQuery] DateOnly? to = null,
		[FromQuery] DateOnly? today = null)
	{
		var entries = await _habitService.GetEntriesAsync(id, from, to, today);
		return Ok(entries);
	}

	// Entries of all habits in a date range (both dates included), for the month view. 'today' is the user's
	// local date, for the habit linked to workouts (see IHabitService.GetEntriesAsync).
	[HttpGet("entries")]
	public async Task<IActionResult> GetAllEntries([FromQuery] DateOnly? from, [FromQuery] DateOnly? to, [FromQuery] DateOnly? today = null)
	{
		if (from is null || to is null)
			return BadRequest(new { message = "Both 'from' and 'to' are required." });
		if (to < from)
			return BadRequest(new { message = "'to' cannot be before 'from'." });
		if (to.Value.DayNumber - from.Value.DayNumber > 366)
			return BadRequest(new { message = "The date range cannot be longer than 366 days." });

		var entries = await _habitService.GetAllEntriesAsync(from.Value, to.Value, today);
		return Ok(entries);
	}

	[HttpGet("{id:int}/labels")]
	public async Task<IActionResult> GetLabels(int id)
	{
		var labels = await _habitService.GetLabelsAsync(id);
		return labels is null ? NotFound() : Ok(labels);
	}

	// ── STATISTICS ────────────────────────────────────────────────────────────

	// Stats for all habits in one call, for the habits list page.
	[HttpGet("stats")]
	public async Task<IActionResult> GetAllStats(
		[FromQuery] bool includeInactive = false,
		[FromQuery] DateOnly? today = null)
	{
		var stats = await _habitService.GetAllStatsAsync(includeInactive, today);
		return Ok(stats);
	}

	[HttpGet("{id:int}/stats")]
	public async Task<IActionResult> GetStats(int id, [FromQuery] DateOnly? today = null)
	{
		var stats = await _habitService.GetStatsAsync(id, today);
		return stats is null ? NotFound() : Ok(stats);
	}
}
