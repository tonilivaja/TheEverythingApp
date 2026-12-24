using System.Globalization;
using TheEverythingApp.Web.Features.Habits;
using static TheEverythingApp.Tests.TestDates;

namespace TheEverythingApp.Tests.Habits;

public class YearGridTests
{
	[Test]
	public void A_week_counts_in_the_month_of_its_thursday()
	{
		// The week 28.12.2026 to 03.01.2027 has its Thursday on 31.12., so it belongs to December.
		Assert.That(YearGrid.WeeksOfMonth(2026, 12), Has.Member(D("2026-12-28")));
		Assert.That(YearGrid.WeeksOfMonth(2027, 1), Has.No.Member(D("2026-12-28")));
		Assert.That(YearGrid.WeeksOfMonth(2027, 1)[0], Is.EqualTo(D("2027-01-04")));
	}

	[TestCase(2026)]
	[TestCase(2027)]
	[TestCase(2028)]
	public void Every_week_of_the_year_counts_in_exactly_one_month(int year)
	{
		var weeks = Enumerable.Range(1, 12).SelectMany(month => YearGrid.WeeksOfMonth(year, month)).ToList();

		Assert.That(weeks, Is.Unique);
		Assert.That(weeks, Has.Count.EqualTo(ISOWeek.GetWeeksInYear(year)));
		Assert.That(weeks, Is.Ordered);
	}

	[Test]
	public void Range_covers_the_year_and_its_split_weeks()
	{
		// 2027 starts on a Friday, so its first ISO week starts on 04.01.; 01.01. to 03.01. still belong to the year.
		var (from, to) = YearGrid.Range(2027);

		Assert.That(from, Is.EqualTo(D("2027-01-01")));
		Assert.That(to, Is.EqualTo(D("2028-01-02")));
	}
}
