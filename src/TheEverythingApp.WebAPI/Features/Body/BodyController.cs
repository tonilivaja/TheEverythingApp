using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheEverythingApp.Application.Common;
using TheEverythingApp.Application.Features.Body;
using TheEverythingApp.Contracts.Features.Body;

namespace TheEverythingApp.WebAPI.Features.Body;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class BodyController : ControllerBase
{
	private readonly IBodyService _bodyService;

	public BodyController(IBodyService bodyService)
	{
		_bodyService = bodyService;
	}

	// ── MEASURES ──────────────────────────────────────────────────────────────

	[HttpGet("measures")]
	public async Task<IActionResult> GetMeasures([FromQuery] bool includeInactive = false)
	{
		var measures = await _bodyService.GetMeasuresAsync(includeInactive);
		return Ok(measures);
	}

	[HttpGet("measures/{id:int}")]
	public async Task<IActionResult> GetMeasure(int id)
	{
		var measure = await _bodyService.GetMeasureAsync(id);
		return measure is null ? NotFound() : Ok(measure);
	}

	[HttpPost("measures")]
	public async Task<IActionResult> CreateMeasure(CreateBodyMeasureRequest request)
	{
		try
		{
			var measure = await _bodyService.CreateMeasureAsync(request);
			return CreatedAtAction(nameof(GetMeasure), new { id = measure.Id }, measure);
		}
		catch (RuleViolationException ex)
		{
			return Conflict(new { message = ex.Message });
		}
	}

	[HttpPut("measures/{id:int}")]
	public async Task<IActionResult> UpdateMeasure(int id, UpdateBodyMeasureRequest request)
	{
		try
		{
			var measure = await _bodyService.UpdateMeasureAsync(id, request);
			return measure is null ? NotFound() : Ok(measure);
		}
		catch (RuleViolationException ex)
		{
			return Conflict(new { message = ex.Message });
		}
	}

	[HttpDelete("measures/{id:int}")]
	public async Task<IActionResult> DeleteMeasure(int id)
	{
		var deleted = await _bodyService.DeleteMeasureAsync(id);
		return deleted ? NoContent() : NotFound();
	}

	// ── MEASUREMENTS ──────────────────────────────────────────────────────────

	// Newest first. All query parameters are optional; the dates are included.
	[HttpGet("measurements")]
	public async Task<IActionResult> GetMeasurements([FromQuery] DateOnly? from, [FromQuery] DateOnly? to, [FromQuery] int? measureId)
	{
		if (from > to)
			return BadRequest(new { message = "'from' must not be after 'to'." });

		var measurements = await _bodyService.GetMeasurementsAsync(from, to, measureId);
		return Ok(measurements);
	}

	[HttpGet("measurements/{id:int}")]
	public async Task<IActionResult> GetMeasurement(int id)
	{
		var measurement = await _bodyService.GetMeasurementAsync(id);
		return measurement is null ? NotFound() : Ok(measurement);
	}

	// Creates or replaces one measurement per value; returns the saved measurements.
	[HttpPost("measurements")]
	public async Task<IActionResult> LogMeasurements(LogMeasurementsRequest request)
	{
		try
		{
			var measurements = await _bodyService.LogMeasurementsAsync(request);
			return Ok(measurements);
		}
		catch (RuleViolationException ex)
		{
			return BadRequest(new { message = ex.Message });
		}
	}

	[HttpPut("measurements/{id:int}")]
	public async Task<IActionResult> UpdateMeasurement(int id, UpdateMeasurementRequest request)
	{
		try
		{
			var measurement = await _bodyService.UpdateMeasurementAsync(id, request);
			return measurement is null ? NotFound() : Ok(measurement);
		}
		catch (RuleViolationException ex)
		{
			return Conflict(new { message = ex.Message });
		}
	}

	[HttpDelete("measurements/{id:int}")]
	public async Task<IActionResult> DeleteMeasurement(int id)
	{
		var deleted = await _bodyService.DeleteMeasurementAsync(id);
		return deleted ? NoContent() : NotFound();
	}
}
