using TheEverythingApp.Contracts.Features.Birthdays;
using TheEverythingApp.Web.Features.Birthdays;
using static TheEverythingApp.Tests.TestDates;

namespace TheEverythingApp.Tests.Birthdays;

[SetCulture("en-US")]
public class BirthdayTextTests
{
	// Today is Wednesday 23.12.2026.
	private static readonly List<BirthdayResponse> Birthdays =
	[
		B("Later", 3, 14, 1990),
		B("Yesterday", 12, 22, 1980),
		B("in three days", 12, 26),
		B("In four days", 12, 27),
		B("Today", 12, 23, 1996),
		B("Anna, tomorrow", 12, 24)
	];

	[Test]
	public void Sorted_by_the_next_birthday_then_by_name()
	{
		var names = BirthdayText.ByNext(Birthdays, Today).Select(u => u.Birthday.Name);

		Assert.That(names, Is.EqualTo(new[] { "Today", "Anna, tomorrow", "in three days", "In four days", "Later", "Yesterday" }));
	}

	[Test]
	public void The_dashboard_shows_today_and_the_next_three_days()
	{
		var soon = BirthdayText.Soon(Birthdays, Today);

		Assert.That(soon.Select(u => (u.Birthday.Name, u.DaysUntil)),
			Is.EqualTo(new[] { ("Today", 0), ("Anna, tomorrow", 1), ("in three days", 3) }));
	}

	[Test]
	public void The_age_on_the_next_birthday_and_the_current_age()
	{
		var byName = BirthdayText.ByNext(Birthdays, Today).ToDictionary(u => u.Birthday.Name);

		// Today: turns 30 today, so 30 now.
		Assert.That((byName["Today"].Age, BirthdayText.CurrentAge(byName["Today"])), Is.EqualTo(((int?)30, (int?)30)));
		// 14.03.2027: turns 37, 36 now.
		Assert.That((byName["Later"].Age, BirthdayText.CurrentAge(byName["Later"])), Is.EqualTo(((int?)37, (int?)36)));
		// 22.12.2027: turned 46 yesterday, turns 47 next.
		Assert.That((byName["Yesterday"].Age, BirthdayText.CurrentAge(byName["Yesterday"])), Is.EqualTo(((int?)47, (int?)46)));
		Assert.That(BirthdayText.CurrentAge(byName["In four days"]), Is.Null);
	}

	[Test]
	public void Texts()
	{
		var upcoming = BirthdayText.ByNext(Birthdays, Today);

		Assert.That(BirthdayText.Date(Birthdays[0]), Is.EqualTo("14 March 1990"));
		Assert.That(BirthdayText.Date(Birthdays[2]), Is.EqualTo("26 December"));
		Assert.That(upcoming.Select(BirthdayText.WhenWithDate).Take(3),
			Is.EqualTo(new[] { "Today", "Tomorrow, Thu 24.12.2026.", "In 3 days, Sat 26.12.2026." }));
		Assert.That(BirthdayText.Turns(30), Is.EqualTo("turns 30"));
		Assert.That(BirthdayText.Turns(null), Is.Empty);
	}

	private static BirthdayResponse B(string name, int month, int day, int? year = null) =>
		new(0, name, month, day, year, null, default);
}
