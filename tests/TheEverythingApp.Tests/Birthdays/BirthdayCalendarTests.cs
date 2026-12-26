using TheEverythingApp.Contracts.Features.Birthdays;
using static TheEverythingApp.Tests.TestDates;

namespace TheEverythingApp.Tests.Birthdays;

public class BirthdayCalendarTests
{
	[TestCase(2, 29, null, true)]
	[TestCase(2, 29, 2028, true)]
	[TestCase(2, 29, 2000, true)]
	[TestCase(2, 29, 2027, false)]
	[TestCase(2, 29, 1900, false)]
	[TestCase(2, 30, null, false)]
	[TestCase(4, 31, null, false)]
	[TestCase(12, 31, 1990, true)]
	[TestCase(13, 1, null, false)]
	[TestCase(1, 0, null, false)]
	public void A_date_exists(int month, int day, int? year, bool expected)
	{
		Assert.That(BirthdayCalendar.Exists(month, day, year), Is.EqualTo(expected));
	}

	// Today is Wednesday 23.12.2026.
	[TestCase(12, 23, "2026-12-23")]
	[TestCase(12, 24, "2026-12-24")]
	[TestCase(12, 22, "2027-12-22")]
	[TestCase(1, 1, "2027-01-01")]
	public void The_next_birthday_is_today_or_later(int month, int day, string expected)
	{
		Assert.That(BirthdayCalendar.Next(month, day, Today), Is.EqualTo(D(expected)));
	}

	[TestCase("2026-12-23", "2027-02-28")]
	[TestCase("2027-03-01", "2028-02-29")]
	[TestCase("2028-02-29", "2028-02-29")]
	[TestCase("2027-02-28", "2027-02-28")]
	public void The_29th_of_february_is_on_the_28th_in_years_that_are_not_leap_years(string today, string expected)
	{
		Assert.That(BirthdayCalendar.Next(2, 29, D(today)), Is.EqualTo(D(expected)));
	}

	[Test]
	public void The_age_is_the_age_on_the_birthday()
	{
		Assert.That(BirthdayCalendar.AgeOn(1990, D("2027-03-14")), Is.EqualTo(37));
		Assert.That(BirthdayCalendar.AgeOn(null, D("2027-03-14")), Is.Null);
	}
}
