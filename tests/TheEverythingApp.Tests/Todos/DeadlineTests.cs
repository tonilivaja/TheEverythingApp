using TheEverythingApp.Web.Features.Todos;
using static TheEverythingApp.Tests.TestDates;

namespace TheEverythingApp.Tests.Todos;

public class DeadlineTests
{
	// Today is Wednesday 23.12.2026.
	[TestCase(DeadlinePreset.OneDay, "2026-12-24")]
	[TestCase(DeadlinePreset.TwoDays, "2026-12-25")]
	[TestCase(DeadlinePreset.ThreeDays, "2026-12-26")]
	[TestCase(DeadlinePreset.EndOfWeek, "2026-12-27")]
	[TestCase(DeadlinePreset.EndOfNextWeek, "2027-01-03")]
	[TestCase(DeadlinePreset.EndOfMonth, "2026-12-31")]
	[TestCase(DeadlinePreset.EndOfQuarter, "2026-12-31")]
	[TestCase(DeadlinePreset.EndOfYear, "2026-12-31")]
	public void Resolve_from_a_wednesday(DeadlinePreset preset, string expected)
	{
		Assert.That(Deadline.Resolve(preset, Today), Is.EqualTo(D(expected)));
	}

	[Test]
	public void No_deadline_has_no_date()
	{
		Assert.That(Deadline.Resolve(DeadlinePreset.None, Today), Is.Null);
	}

	[TestCase("2026-12-27", "2026-12-27", "2027-01-03")]
	[TestCase("2026-12-28", "2027-01-03", "2027-01-10")]
	public void A_week_ends_on_sunday(string today, string endOfWeek, string endOfNextWeek)
	{
		Assert.That(Deadline.Resolve(DeadlinePreset.EndOfWeek, D(today)), Is.EqualTo(D(endOfWeek)));
		Assert.That(Deadline.Resolve(DeadlinePreset.EndOfNextWeek, D(today)), Is.EqualTo(D(endOfNextWeek)));
	}

	[TestCase("2026-01-01", "2026-03-31")]
	[TestCase("2026-03-31", "2026-03-31")]
	[TestCase("2026-04-01", "2026-06-30")]
	[TestCase("2026-08-15", "2026-09-30")]
	[TestCase("2026-10-01", "2026-12-31")]
	public void End_of_quarter(string today, string expected)
	{
		Assert.That(Deadline.Resolve(DeadlinePreset.EndOfQuarter, D(today)), Is.EqualTo(D(expected)));
	}

	[TestCase("2028-02-10", "2028-02-29")]
	[TestCase("2027-02-10", "2027-02-28")]
	public void End_of_month_in_february(string today, string expected)
	{
		Assert.That(Deadline.Resolve(DeadlinePreset.EndOfMonth, D(today)), Is.EqualTo(D(expected)));
	}
}
