namespace TheEverythingApp.Web.Features.Settings;

public enum DateRangePreset
{
	All,
	ThisWeek,
	LastWeek,
	ThisMonth,
	LastMonth,
	ThisYear,
	LastYear,
	Custom
}

// The period chosen for an export, an import or the workout statistics. Weeks run Monday to Sunday. A null From or To means no limit on that side.
public class DateRange
{
	public DateRangePreset Preset { get; set; } = DateRangePreset.All;
	public DateTime? CustomFrom { get; set; }
	public DateTime? CustomTo { get; set; }

	public (DateOnly? From, DateOnly? To) Resolve(DateOnly today)
	{
		var month = new DateOnly(today.Year, today.Month, 1);
		var year = new DateOnly(today.Year, 1, 1);
		var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));

		return Preset switch
		{
			DateRangePreset.ThisWeek => (monday, monday.AddDays(6)),
			DateRangePreset.LastWeek => (monday.AddDays(-7), monday.AddDays(-1)),
			DateRangePreset.ThisMonth => (month, month.AddMonths(1).AddDays(-1)),
			DateRangePreset.LastMonth => (month.AddMonths(-1), month.AddDays(-1)),
			DateRangePreset.ThisYear => (year, year.AddYears(1).AddDays(-1)),
			DateRangePreset.LastYear => (year.AddYears(-1), year.AddDays(-1)),
			DateRangePreset.Custom => (ToDate(CustomFrom), ToDate(CustomTo)),
			_ => (null, null)
		};
	}

	public bool IsValid(DateOnly today) => Resolve(today) is not ({ } from, { } to) || from <= to;

	public static string Name(DateRangePreset preset) => preset switch
	{
		DateRangePreset.All => "All dates",
		DateRangePreset.ThisWeek => "This week",
		DateRangePreset.LastWeek => "Last week",
		DateRangePreset.ThisMonth => "This month",
		DateRangePreset.LastMonth => "Last month",
		DateRangePreset.ThisYear => "This year",
		DateRangePreset.LastYear => "Last year",
		_ => "Custom"
	};

	private static DateOnly? ToDate(DateTime? value) => value is { } date ? DateOnly.FromDateTime(date) : null;
}
