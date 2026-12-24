using TheEverythingApp.Web.Features.Settings;
using static TheEverythingApp.Tests.TestDates;

namespace TheEverythingApp.Tests.Settings;

public class DateRangeTests
{
	// Today is Wednesday 23.12.2026.
	[TestCase(DateRangePreset.ThisWeek, "2026-12-21", "2026-12-27")]
	[TestCase(DateRangePreset.LastWeek, "2026-12-14", "2026-12-20")]
	[TestCase(DateRangePreset.ThisMonth, "2026-12-01", "2026-12-31")]
	[TestCase(DateRangePreset.LastMonth, "2026-11-01", "2026-11-30")]
	[TestCase(DateRangePreset.ThisYear, "2026-01-01", "2026-12-31")]
	[TestCase(DateRangePreset.LastYear, "2025-01-01", "2025-12-31")]
	public void Resolve(DateRangePreset preset, string from, string to)
	{
		var range = new DateRange { Preset = preset };

		Assert.That(range.Resolve(Today), Is.EqualTo(((DateOnly?)D(from), (DateOnly?)D(to))));
	}

	[Test]
	public void All_dates_has_no_limits()
	{
		Assert.That(new DateRange().Resolve(Today), Is.EqualTo(((DateOnly?)null, (DateOnly?)null)));
	}

	[Test]
	public void Last_month_in_january_is_december_of_the_year_before()
	{
		var range = new DateRange { Preset = DateRangePreset.LastMonth };

		Assert.That(range.Resolve(D("2027-01-10")), Is.EqualTo(((DateOnly?)D("2026-12-01"), (DateOnly?)D("2026-12-31"))));
	}

	[Test]
	public void A_custom_range_is_invalid_when_from_is_after_to()
	{
		var valid = new DateRange { Preset = DateRangePreset.Custom, CustomFrom = new DateTime(2026, 1, 1), CustomTo = new DateTime(2026, 2, 1) };
		var invalid = new DateRange { Preset = DateRangePreset.Custom, CustomFrom = new DateTime(2026, 2, 1), CustomTo = new DateTime(2026, 1, 1) };
		var openEnded = new DateRange { Preset = DateRangePreset.Custom, CustomFrom = new DateTime(2026, 2, 1) };

		Assert.That(valid.IsValid(Today), Is.True);
		Assert.That(invalid.IsValid(Today), Is.False);
		Assert.That(openEnded.IsValid(Today), Is.True);
	}
}
