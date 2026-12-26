using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheEverythingApp.Application.Common;
using TheEverythingApp.Application.Features.Birthdays;
using TheEverythingApp.Contracts.Features.Birthdays;

namespace TheEverythingApp.WebAPI.Features.Birthdays;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class BirthdaysController : ControllerBase
{
	private readonly IBirthdayService _birthdayService;

	public BirthdaysController(IBirthdayService birthdayService)
	{
		_birthdayService = birthdayService;
	}

	[HttpGet]
	public async Task<IActionResult> GetAll()
	{
		var birthdays = await _birthdayService.GetAllAsync();
		return Ok(birthdays);
	}

	[HttpGet("{id:int}")]
	public async Task<IActionResult> GetById(int id)
	{
		var birthday = await _birthdayService.GetByIdAsync(id);
		return birthday is null ? NotFound() : Ok(birthday);
	}

	[HttpPost]
	public async Task<IActionResult> Create(CreateBirthdayRequest request)
	{
		try
		{
			var birthday = await _birthdayService.CreateAsync(request);
			return CreatedAtAction(nameof(GetById), new { id = birthday.Id }, birthday);
		}
		catch (RuleViolationException ex)
		{
			return BadRequest(new { message = ex.Message });
		}
	}

	[HttpPut("{id:int}")]
	public async Task<IActionResult> Update(int id, UpdateBirthdayRequest request)
	{
		try
		{
			var birthday = await _birthdayService.UpdateAsync(id, request);
			return birthday is null ? NotFound() : Ok(birthday);
		}
		catch (RuleViolationException ex)
		{
			return BadRequest(new { message = ex.Message });
		}
	}

	[HttpDelete("{id:int}")]
	public async Task<IActionResult> Delete(int id)
	{
		var deleted = await _birthdayService.DeleteAsync(id);
		return deleted ? NoContent() : NotFound();
	}
}
