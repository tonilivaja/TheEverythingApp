using System.Globalization;
using Microsoft.EntityFrameworkCore;
using TheEverythingApp.Application.Common;
using TheEverythingApp.Application.Features.Birthdays;
using TheEverythingApp.Contracts.Features.Birthdays;
using TheEverythingApp.Infrastructure.Persistence;

namespace TheEverythingApp.Infrastructure.Features.Birthdays;

public class BirthdayService : IBirthdayService
{
	private readonly AppDbContext _context;

	public BirthdayService(AppDbContext context)
	{
		_context = context;
	}

	public async Task<IEnumerable<BirthdayResponse>> GetAllAsync()
	{
		return await _context.Birthdays
			.AsNoTracking()
			.OrderBy(b => b.Month)
			.ThenBy(b => b.Day)
			.ThenBy(b => b.Name)
			.Select(b => ToResponse(b))
			.ToListAsync();
	}

	public async Task<BirthdayResponse?> GetByIdAsync(int id)
	{
		var birthday = await _context.Birthdays.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id);
		return birthday is null ? null : ToResponse(birthday);
	}

	public async Task<BirthdayResponse> CreateAsync(CreateBirthdayRequest request)
	{
		Validate(request.Month, request.Day, request.Year);

		var birthday = new Birthday();
		Apply(birthday, request.Name, request.Month, request.Day, request.Year, request.Notes);

		_context.Birthdays.Add(birthday);
		await _context.SaveChangesAsync();
		return ToResponse(birthday);
	}

	public async Task<BirthdayResponse?> UpdateAsync(int id, UpdateBirthdayRequest request)
	{
		var birthday = await _context.Birthdays.FindAsync(id);
		if (birthday is null)
			return null;

		Validate(request.Month, request.Day, request.Year);
		Apply(birthday, request.Name, request.Month, request.Day, request.Year, request.Notes);

		await _context.SaveChangesAsync();
		return ToResponse(birthday);
	}

	public async Task<bool> DeleteAsync(int id)
	{
		var deleted = await _context.Birthdays.Where(b => b.Id == id).ExecuteDeleteAsync();
		return deleted > 0;
	}

	private static void Validate(int month, int day, int? year)
	{
		if (!BirthdayCalendar.Exists(month, day))
			throw new RuleViolationException($"{DayAndMonth(month, day)} does not exist.");
		if (year is { } y && !BirthdayCalendar.Exists(month, day, y))
			throw new RuleViolationException($"{DayAndMonth(month, day)} {y} does not exist: {y} is not a leap year.");
		// One day of tolerance: the server uses UTC, and the user's local date can be a day later.
		if (year is { } born && new DateOnly(born, month, day) > DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1))
			throw new RuleViolationException("The birthday cannot be in the future.");
	}

	// For example "31 April". Month names in English, whatever the server's culture.
	private static string DayAndMonth(int month, int day) =>
		month is >= 1 and <= 12 ? $"{day} {CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(month)}" : $"{day}.{month}.";

	private static void Apply(Birthday birthday, string name, int month, int day, int? year, string? notes)
	{
		birthday.Name = name.Trim();
		birthday.Month = month;
		birthday.Day = day;
		birthday.Year = year;
		birthday.Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
	}

	private static BirthdayResponse ToResponse(Birthday b) =>
		new(b.Id, b.Name, b.Month, b.Day, b.Year, b.Notes, b.CreatedAt);
}
