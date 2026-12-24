using TheEverythingApp.Contracts.Features.Body;
using TheEverythingApp.Web.Features.Body;
using static TheEverythingApp.Tests.TestDates;

namespace TheEverythingApp.Tests.Body;

[SetCulture("en-US")]
public class BodyTextTests
{
	[TestCase(0.4, "+0.4 kg")]
	[TestCase(-1.2, "−1.2 kg")]
	[TestCase(0, "±0 kg")]
	[TestCase(1234.5, "+1,234.5 kg")]
	public void Change(decimal delta, string expected)
	{
		Assert.That(BodyText.Change(delta, "kg"), Is.EqualTo(expected));
	}

	[TestCase(BodyGoal.Decrease, -0.5, "good")]
	[TestCase(BodyGoal.Decrease, 0.5, "bad")]
	[TestCase(BodyGoal.Increase, 0.5, "good")]
	[TestCase(BodyGoal.Increase, -0.5, "bad")]
	[TestCase(BodyGoal.None, 0.5, "")]
	[TestCase(BodyGoal.Decrease, 0, "")]
	public void ChangeClass_follows_the_goal(BodyGoal goal, decimal delta, string expected)
	{
		Assert.That(BodyText.ChangeClass(goal, delta), Is.EqualTo(expected));
	}

	[TestCase(0, "today")]
	[TestCase(-2, "today")]
	[TestCase(1, "yesterday")]
	[TestCase(13, "13 days ago")]
	[TestCase(14, "2 weeks ago")]
	[TestCase(59, "8 weeks ago")]
	[TestCase(60, "2 months ago")]
	[TestCase(729, "24 months ago")]
	[TestCase(730, "2 years ago")]
	public void Ago(int daysAgo, string expected)
	{
		Assert.That(BodyText.Ago(Today.AddDays(-daysAgo), Today), Is.EqualTo(expected));
	}

	[TestCase(BodyGoal.Decrease, 80, 88, 84, 0.5)]
	[TestCase(BodyGoal.Decrease, 80, 88, 79, 1.0)]
	[TestCase(BodyGoal.Decrease, 80, 88, 90, 0.0)]
	[TestCase(BodyGoal.Increase, 40, 36, 38, 0.5)]
	[TestCase(BodyGoal.Increase, 40, 40, 40, 1.0)]
	public void Progress_from_the_first_measurement_to_the_target(BodyGoal goal, decimal target, decimal first, decimal latest, double expected)
	{
		Assert.That(BodyText.Progress(Measure(goal, target), first, latest), Is.EqualTo(expected).Within(0.0001));
	}

	[Test]
	public void Progress_is_null_without_a_target()
	{
		Assert.That(BodyText.Progress(Measure(BodyGoal.Decrease, null), 88, 84), Is.Null);
	}

	[TestCase(82, true, "Target 80 kg · 2 kg to go")]
	[TestCase(79.5, true, "Target 80 kg · reached")]
	[TestCase(82, false, "80 kg · 2 kg to go")]
	public void TargetText(decimal latest, bool label, string expected)
	{
		Assert.That(BodyText.TargetText(Measure(BodyGoal.Decrease, 80), latest, label), Is.EqualTo(expected));
	}

	[Test]
	public void TargetText_without_a_measurement_or_a_target()
	{
		Assert.That(BodyText.TargetText(Measure(BodyGoal.Decrease, 80), null), Is.EqualTo("Target 80 kg"));
		Assert.That(BodyText.TargetText(Measure(BodyGoal.None, null), 82), Is.Null);
	}

	[Test]
	public void PeriodStart_of_all_is_the_first_measurement()
	{
		var measurements = new[] { Measurement("2026-03-01"), Measurement("2025-11-15"), Measurement("2026-12-01") };

		Assert.That(BodyText.PeriodStart(0, Today, measurements), Is.EqualTo(D("2025-11-15")));
		Assert.That(BodyText.PeriodStart(0, Today, []), Is.EqualTo(Today));
		Assert.That(BodyText.PeriodStart(90, Today, measurements), Is.EqualTo(Today.AddDays(-90)));
	}

	private static BodyMeasureResponse Measure(BodyGoal goal, decimal? target) =>
		new(1, "Weight", "kg", goal, target, true, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), 0);

	private static BodyMeasurementResponse Measurement(string date) =>
		new(1, 1, D(date), 80, null, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
}
