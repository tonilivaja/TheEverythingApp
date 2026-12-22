using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using TheEverythingApp.Application.Features.Data;
using TheEverythingApp.Contracts.Features.Data;

namespace TheEverythingApp.WebAPI.Features.Data;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class DataController : ControllerBase
{
	private static readonly JsonSerializerOptions FileJsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

	private readonly IDataService _dataService;

	public DataController(IDataService dataService)
	{
		_dataService = dataService;
	}

	// Returns the export as a file download, so a plain link in the browser saves it.
	[HttpGet("export")]
	public async Task<IActionResult> Export([FromQuery] DateOnly? from, [FromQuery] DateOnly? to)
	{
		if (from > to)
			return BadRequest(new { message = "'From' must not be after 'To'." });

		var export = await _dataService.ExportAsync(from, to);
		var bytes = JsonSerializer.SerializeToUtf8Bytes(export, FileJsonOptions);
		var range = from is null && to is null ? "all" : $"{from:yyyy-MM-dd}_{to:yyyy-MM-dd}".Trim('_');
		return File(bytes, "application/json", $"everything-export-{range}.json");
	}

	[HttpPost("import")]
	[RequestSizeLimit(20_000_000)]
	public async Task<IActionResult> Import(ImportRequest request)
	{
		if (request.From > request.To)
			return BadRequest(new { message = "'From' must not be after 'To'." });

		var result = await _dataService.ImportAsync(request);
		return Ok(result);
	}
}
