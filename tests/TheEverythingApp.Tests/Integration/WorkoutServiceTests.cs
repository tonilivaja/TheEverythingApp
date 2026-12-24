using TheEverythingApp.Application.Common;
using TheEverythingApp.Contracts.Features.Workouts;
using TheEverythingApp.Infrastructure.Features.Workouts;
using static TheEverythingApp.Tests.TestDates;

namespace TheEverythingApp.Tests.Integration;

public class WorkoutServiceTests : DatabaseTest
{
	private WorkoutService Service => new(Db);

	[Test]
	public async Task A_type_name_must_be_unique_ignoring_case()
	{
		await Service.CreateTypeAsync(new CreateWorkoutTypeRequest("Push", WorkoutKind.Strength));

		await Assert.ThrowsAsync<RuleViolationException>(() => Service.CreateTypeAsync(new CreateWorkoutTypeRequest("PUSH", WorkoutKind.Cardio)));
	}

	[Test]
	public async Task A_type_with_workouts_cannot_be_deleted()
	{
		var push = await Service.CreateTypeAsync(new CreateWorkoutTypeRequest("Push", WorkoutKind.Strength));
		var run = await Service.CreateTypeAsync(new CreateWorkoutTypeRequest("Run", WorkoutKind.Cardio));
		await Service.LogWorkoutAsync(new LogWorkoutRequest(Today, push.Id));

		await Assert.ThrowsAsync<RuleViolationException>(() => Service.DeleteTypeAsync(push.Id));
		Assert.That(await Service.DeleteTypeAsync(run.Id), Is.True);
	}

	[Test]
	public async Task A_workout_needs_an_existing_type()
	{
		await Assert.ThrowsAsync<RuleViolationException>(() => Service.LogWorkoutAsync(new LogWorkoutRequest(Today, 999)));
	}

	[Test]
	public async Task Muscle_groups_are_saved_once_in_the_order_of_the_enum()
	{
		var type = await Service.CreateTypeAsync(new CreateWorkoutTypeRequest("Push", WorkoutKind.Strength,
			[MuscleGroup.Triceps, MuscleGroup.Chest, MuscleGroup.Triceps]));

		Assert.That(type.MuscleGroups, Is.EqualTo(new[] { MuscleGroup.Chest, MuscleGroup.Triceps }));
	}

	[Test]
	public async Task Statistics_of_a_period()
	{
		var push = await Service.CreateTypeAsync(new CreateWorkoutTypeRequest("Push", WorkoutKind.Strength, [MuscleGroup.Chest, MuscleGroup.Triceps]));
		var run = await Service.CreateTypeAsync(new CreateWorkoutTypeRequest("Run", WorkoutKind.Cardio, [MuscleGroup.Calves]));
		await Service.LogWorkoutAsync(new LogWorkoutRequest(D("2026-06-01"), push.Id, 60));
		await Service.LogWorkoutAsync(new LogWorkoutRequest(D("2026-06-03"), push.Id, 45));
		await Service.LogWorkoutAsync(new LogWorkoutRequest(D("2026-06-03"), run.Id, 30));
		await Service.LogWorkoutAsync(new LogWorkoutRequest(D("2026-06-10"), run.Id));

		var stats = await Service.GetStatsAsync(D("2026-06-01"), D("2026-06-07"), null);

		Assert.That(stats.Workouts, Is.EqualTo(3));
		Assert.That(stats.DaysWithWorkout, Is.EqualTo(2));
		Assert.That(stats.TotalMinutes, Is.EqualTo(135));
		Assert.That(stats.FirstDate, Is.EqualTo(D("2026-06-01")));
		Assert.That(stats.ByType.Select(t => (t.Name, t.Workouts, t.Minutes)), Is.EqualTo(new[] { ("Push", 2, 105), ("Run", 1, 30) }));
		Assert.That(stats.ByKind.Select(k => (k.Kind, k.Workouts)),
			Is.EqualTo(new[] { (WorkoutKind.Strength, 2), (WorkoutKind.Cardio, 1), (WorkoutKind.Mobility, 0) }));
		Assert.That(stats.ByMuscleGroup, Has.Count.EqualTo(Enum.GetValues<MuscleGroup>().Length));
		Assert.That(stats.ByMuscleGroup.Single(m => m.MuscleGroup == MuscleGroup.Chest).Workouts, Is.EqualTo(2));
		Assert.That(stats.ByMuscleGroup.Single(m => m.MuscleGroup == MuscleGroup.Calves).Workouts, Is.EqualTo(1));
	}
}
