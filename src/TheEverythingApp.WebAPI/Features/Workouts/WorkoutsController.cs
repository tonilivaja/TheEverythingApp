using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheEverythingApp.Application.Common;
using TheEverythingApp.Application.Features.Workouts;
using TheEverythingApp.Contracts.Features.Workouts;

namespace TheEverythingApp.WebAPI.Features.Workouts;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class WorkoutsController : ControllerBase
{
	private readonly IWorkoutService _workoutService;

	public WorkoutsController(IWorkoutService workoutService)
	{
		_workoutService = workoutService;
	}

	// ── TYPES ─────────────────────────────────────────────────────────────────

	[HttpGet("types")]
	public async Task<IActionResult> GetTypes([FromQuery] bool includeInactive = false)
	{
		var types = await _workoutService.GetTypesAsync(includeInactive);
		return Ok(types);
	}

	[HttpGet("types/{id:int}")]
	public async Task<IActionResult> GetWorkoutType(int id)
	{
		var type = await _workoutService.GetTypeAsync(id);
		return type is null ? NotFound() : Ok(type);
	}

	[HttpPost("types")]
	public async Task<IActionResult> CreateType(CreateWorkoutTypeRequest request)
	{
		try
		{
			var type = await _workoutService.CreateTypeAsync(request);
			return CreatedAtAction(nameof(GetWorkoutType), new { id = type.Id }, type);
		}
		catch (RuleViolationException ex)
		{
			return Conflict(new { message = ex.Message });
		}
	}

	[HttpPut("types/{id:int}")]
	public async Task<IActionResult> UpdateType(int id, UpdateWorkoutTypeRequest request)
	{
		try
		{
			var type = await _workoutService.UpdateTypeAsync(id, request);
			return type is null ? NotFound() : Ok(type);
		}
		catch (RuleViolationException ex)
		{
			return Conflict(new { message = ex.Message });
		}
	}

	[HttpDelete("types/{id:int}")]
	public async Task<IActionResult> DeleteType(int id)
	{
		try
		{
			var deleted = await _workoutService.DeleteTypeAsync(id);
			return deleted ? NoContent() : NotFound();
		}
		catch (RuleViolationException ex)
		{
			return Conflict(new { message = ex.Message });
		}
	}

	// ── WORKOUTS ──────────────────────────────────────────────────────────────

	// Newest first. All query parameters are optional; the dates are included.
	[HttpGet]
	public async Task<IActionResult> GetWorkouts([FromQuery] DateOnly? from, [FromQuery] DateOnly? to, [FromQuery] int? typeId)
	{
		if (from > to)
			return BadRequest(new { message = "'from' must not be after 'to'." });

		var workouts = await _workoutService.GetWorkoutsAsync(from, to, typeId);
		return Ok(workouts);
	}

	[HttpGet("{id:int}")]
	public async Task<IActionResult> GetWorkout(int id)
	{
		var workout = await _workoutService.GetWorkoutAsync(id);
		return workout is null ? NotFound() : Ok(workout);
	}

	[HttpPost]
	public async Task<IActionResult> LogWorkout(LogWorkoutRequest request)
	{
		try
		{
			var workout = await _workoutService.LogWorkoutAsync(request);
			return CreatedAtAction(nameof(GetWorkout), new { id = workout.Id }, workout);
		}
		catch (RuleViolationException ex)
		{
			return BadRequest(new { message = ex.Message });
		}
	}

	[HttpPut("{id:int}")]
	public async Task<IActionResult> UpdateWorkout(int id, UpdateWorkoutRequest request)
	{
		try
		{
			var workout = await _workoutService.UpdateWorkoutAsync(id, request);
			return workout is null ? NotFound() : Ok(workout);
		}
		catch (RuleViolationException ex)
		{
			return BadRequest(new { message = ex.Message });
		}
	}

	[HttpDelete("{id:int}")]
	public async Task<IActionResult> DeleteWorkout(int id)
	{
		var deleted = await _workoutService.DeleteWorkoutAsync(id);
		return deleted ? NoContent() : NotFound();
	}

	// ── STATISTICS ────────────────────────────────────────────────────────────

	[HttpGet("stats")]
	public async Task<IActionResult> GetStats([FromQuery] DateOnly? from, [FromQuery] DateOnly? to, [FromQuery] int? typeId)
	{
		if (from > to)
			return BadRequest(new { message = "'from' must not be after 'to'." });

		var stats = await _workoutService.GetStatsAsync(from, to, typeId);
		return Ok(stats);
	}
}
