using Microsoft.EntityFrameworkCore;
using TheEverythingApp.Application.Common;
using TheEverythingApp.Contracts.Features.Body;
using TheEverythingApp.Infrastructure.Features.Body;
using static TheEverythingApp.Tests.TestDates;

namespace TheEverythingApp.Tests.Integration;

public class BodyServiceTests : DatabaseTest
{
	private BodyService Service => new(Db);

	[Test]
	public async Task A_measure_name_must_be_unique_ignoring_case()
	{
		await Service.CreateMeasureAsync(new CreateBodyMeasureRequest("Weight", "kg"));

		await Assert.ThrowsAsync<RuleViolationException>(() => Service.CreateMeasureAsync(new CreateBodyMeasureRequest(" weight ", "kg")));
	}

	[Test]
	public async Task Renaming_a_measure_to_its_own_name_in_other_case_is_allowed()
	{
		var weight = await Service.CreateMeasureAsync(new CreateBodyMeasureRequest("Weight", "kg"));

		var updated = await Service.UpdateMeasureAsync(weight.Id, new UpdateBodyMeasureRequest("WEIGHT", "kg", BodyGoal.None, null, true));

		Assert.That(updated!.Name, Is.EqualTo("WEIGHT"));
	}

	[Test]
	public async Task The_target_is_dropped_without_a_goal()
	{
		var measure = await Service.CreateMeasureAsync(new CreateBodyMeasureRequest("Weight", "kg", BodyGoal.None, 80));

		Assert.That(measure.TargetValue, Is.Null);
	}

	[Test]
	public async Task Logging_a_measure_again_on_the_same_date_replaces_the_value()
	{
		var weight = await Service.CreateMeasureAsync(new CreateBodyMeasureRequest("Weight", "kg", BodyGoal.Decrease, 80));
		var waist = await Service.CreateMeasureAsync(new CreateBodyMeasureRequest("Waist", "cm"));

		await Service.LogMeasurementsAsync(new LogMeasurementsRequest(Today, [new(weight.Id, 82.4m), new(waist.Id, 94)]));
		await Service.LogMeasurementsAsync(new LogMeasurementsRequest(Today, [new(weight.Id, 82.1m, "  after run  ")]));

		var saved = await NewContext().BodyMeasurements.OrderBy(x => x.BodyMeasureId).ToListAsync();
		Assert.That(saved.Select(x => x.Value), Is.EqualTo(new[] { 82.1m, 94m }));
		Assert.That(saved[0].Notes, Is.EqualTo("after run"));
	}

	[Test]
	public async Task Logging_rejects_an_unknown_measure_and_a_measure_named_twice()
	{
		var weight = await Service.CreateMeasureAsync(new CreateBodyMeasureRequest("Weight", "kg"));

		await Assert.ThrowsAsync<RuleViolationException>(() =>
			Service.LogMeasurementsAsync(new LogMeasurementsRequest(Today, [new(weight.Id, 82), new(999, 1)])));
		await Assert.ThrowsAsync<RuleViolationException>(() =>
			Service.LogMeasurementsAsync(new LogMeasurementsRequest(Today, [new(weight.Id, 82), new(weight.Id, 83)])));
		Assert.That(await NewContext().BodyMeasurements.CountAsync(), Is.Zero);
	}

	[Test]
	public async Task A_measurement_cannot_move_to_a_date_that_already_has_one()
	{
		var weight = await Service.CreateMeasureAsync(new CreateBodyMeasureRequest("Weight", "kg"));
		await Service.LogMeasurementsAsync(new LogMeasurementsRequest(D("2026-12-01"), [new(weight.Id, 83)]));
		var later = (await Service.LogMeasurementsAsync(new LogMeasurementsRequest(D("2026-12-08"), [new(weight.Id, 82)])))[0];

		await Assert.ThrowsAsync<RuleViolationException>(() =>
			Service.UpdateMeasurementAsync(later.Id, new UpdateMeasurementRequest(D("2026-12-01"), 82)));

		var moved = await Service.UpdateMeasurementAsync(later.Id, new UpdateMeasurementRequest(D("2026-12-09"), 81.9m));
		Assert.That(moved!.Date, Is.EqualTo(D("2026-12-09")));
	}

	[Test]
	public async Task Deleting_a_measure_deletes_its_measurements()
	{
		var weight = await Service.CreateMeasureAsync(new CreateBodyMeasureRequest("Weight", "kg"));
		var waist = await Service.CreateMeasureAsync(new CreateBodyMeasureRequest("Waist", "cm"));
		await Service.LogMeasurementsAsync(new LogMeasurementsRequest(Today, [new(weight.Id, 82), new(waist.Id, 94)]));

		Assert.That(await Service.DeleteMeasureAsync(weight.Id), Is.True);

		var left = await NewContext().BodyMeasurements.ToListAsync();
		Assert.That(left.Select(x => x.BodyMeasureId), Is.EqualTo(new[] { waist.Id }));
	}

	[Test]
	public async Task Inactive_measures_are_listed_only_when_asked_for()
	{
		var weight = await Service.CreateMeasureAsync(new CreateBodyMeasureRequest("Weight", "kg"));
		var neck = await Service.CreateMeasureAsync(new CreateBodyMeasureRequest("Neck", "cm"));
		await Service.UpdateMeasureAsync(neck.Id, new UpdateBodyMeasureRequest("Neck", "cm", BodyGoal.None, null, false));
		await Service.LogMeasurementsAsync(new LogMeasurementsRequest(Today, [new(weight.Id, 82)]));

		var active = (await Service.GetMeasuresAsync(false)).ToList();
		var all = (await Service.GetMeasuresAsync(true)).ToList();

		Assert.That(active.Select(m => m.Name), Is.EqualTo(new[] { "Weight" }));
		Assert.That(active[0].MeasurementCount, Is.EqualTo(1));
		Assert.That(all.Select(m => m.Name), Is.EqualTo(new[] { "Weight", "Neck" }));
	}
}
