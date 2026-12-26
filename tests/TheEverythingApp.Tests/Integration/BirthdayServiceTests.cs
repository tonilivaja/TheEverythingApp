using TheEverythingApp.Application.Common;
using TheEverythingApp.Contracts.Features.Birthdays;
using TheEverythingApp.Infrastructure.Features.Birthdays;

namespace TheEverythingApp.Tests.Integration;

public class BirthdayServiceTests : DatabaseTest
{
	private BirthdayService Service => new(Db);

	[Test]
	public async Task Name_and_notes_are_trimmed_and_empty_notes_are_null()
	{
		var created = await Service.CreateAsync(new CreateBirthdayRequest("  Anna  ", 3, 14, 1990, "   "));
		var updated = await Service.UpdateAsync(created.Id, new UpdateBirthdayRequest("Anna", 3, 14, null, "  Books  "));

		Assert.That((created.Name, created.Notes), Is.EqualTo(("Anna", (string?)null)));
		Assert.That((updated!.Year, updated.Notes), Is.EqualTo(((int?)null, "Books")));
	}

	[Test]
	public async Task Sorted_by_month_day_and_name()
	{
		await Service.CreateAsync(new CreateBirthdayRequest("Marko", 12, 1, null, null));
		await Service.CreateAsync(new CreateBirthdayRequest("Ivana", 3, 14, null, null));
		await Service.CreateAsync(new CreateBirthdayRequest("Ana", 3, 14, null, null));
		await Service.CreateAsync(new CreateBirthdayRequest("Petra", 1, 30, null, null));

		var names = (await Service.GetAllAsync()).Select(b => b.Name);

		Assert.That(names, Is.EqualTo(new[] { "Petra", "Ana", "Ivana", "Marko" }));
	}

	[Test]
	public async Task The_29th_of_february_needs_a_leap_year_or_no_year()
	{
		await Service.CreateAsync(new CreateBirthdayRequest("Leap", 2, 29, 2000, null));
		await Service.CreateAsync(new CreateBirthdayRequest("No year", 2, 29, null, null));

		var ex = await Assert.ThrowsAsync<RuleViolationException>(() => Service.CreateAsync(new CreateBirthdayRequest("Not leap", 2, 29, 2001, null)));

		Assert.That(ex!.Message, Is.EqualTo("29 February 2001 does not exist: 2001 is not a leap year."));
	}

	[Test]
	public async Task A_date_that_does_not_exist_is_rejected()
	{
		var birthday = await Service.CreateAsync(new CreateBirthdayRequest("Anna", 4, 30, null, null));

		var ex = await Assert.ThrowsAsync<RuleViolationException>(() => Service.UpdateAsync(birthday.Id, new UpdateBirthdayRequest("Anna", 4, 31, null, null)));

		Assert.That(ex!.Message, Is.EqualTo("31 April does not exist."));
	}

	[Test]
	public async Task A_birthday_in_the_future_is_rejected()
	{
		var nextYear = DateTime.UtcNow.Year + 1;

		var ex = await Assert.ThrowsAsync<RuleViolationException>(() => Service.CreateAsync(new CreateBirthdayRequest("Baby", 1, 1, nextYear, null)));

		Assert.That(ex!.Message, Is.EqualTo("The birthday cannot be in the future."));
	}

	[Test]
	public async Task Updating_or_deleting_a_birthday_that_does_not_exist()
	{
		Assert.That(await Service.UpdateAsync(999, new UpdateBirthdayRequest("Anna", 1, 1, null, null)), Is.Null);
		Assert.That(await Service.DeleteAsync(999), Is.False);
	}
}
