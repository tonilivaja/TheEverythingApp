using System.Text.Json;
using TheEverythingApp.Contracts.Features.Birthdays;
using TheEverythingApp.Contracts.Features.Body;
using TheEverythingApp.Contracts.Features.Data;
using TheEverythingApp.Contracts.Features.Habits;
using TheEverythingApp.Contracts.Features.Todos;
using TheEverythingApp.Contracts.Features.Workouts;
using TheEverythingApp.Infrastructure.Features.Birthdays;
using TheEverythingApp.Infrastructure.Features.Body;
using TheEverythingApp.Infrastructure.Features.Data;
using TheEverythingApp.Infrastructure.Features.Habits;
using TheEverythingApp.Infrastructure.Features.Todos;
using TheEverythingApp.Infrastructure.Features.Workouts;
using static TheEverythingApp.Tests.TestDates;

namespace TheEverythingApp.Tests.Integration;

public class DataServiceTests : DatabaseTest
{
	private DataService Service => new(Db);

	[Test]
	public async Task Export_then_import_into_an_empty_database_gives_the_same_export()
	{
		await SeedAsync();
		var export = await Service.ExportAsync(null, null);

		await TestDatabase.ResetAsync();
		var result = await new DataService(NewContext()).ImportAsync(new ImportRequest(export, null, null, false));
		var again = await new DataService(NewContext()).ExportAsync(null, null);

		Assert.That(result.HabitsCreated, Is.EqualTo(2));
		Assert.That(result.EntriesCreated, Is.EqualTo(3));
		Assert.That(result.TodosCreated, Is.EqualTo(2));
		Assert.That(result.WorkoutTypesCreated, Is.EqualTo(1));
		Assert.That(result.WorkoutsCreated, Is.EqualTo(2));
		Assert.That(result.BodyMeasuresCreated, Is.EqualTo(1));
		Assert.That(result.BodyMeasurementsCreated, Is.EqualTo(2));
		Assert.That(result.BirthdaysCreated, Is.EqualTo(2));
		Assert.That(Json(again), Is.EqualTo(Json(export)));
	}

	[Test]
	public async Task Importing_the_same_file_again_skips_or_replaces_everything()
	{
		await SeedAsync();
		var export = await Service.ExportAsync(null, null);

		var skipped = await new DataService(NewContext()).ImportAsync(new ImportRequest(export, null, null, false));
		var replaced = await new DataService(NewContext()).ImportAsync(new ImportRequest(export, null, null, true));

		Assert.That((skipped.HabitsCreated, skipped.EntriesCreated, skipped.EntriesSkipped), Is.EqualTo((0, 0, 3)));
		Assert.That((skipped.TodosCreated, skipped.TodosSkipped), Is.EqualTo((0, 2)));
		Assert.That((skipped.WorkoutsCreated, skipped.WorkoutsSkipped), Is.EqualTo((0, 2)));
		Assert.That((skipped.BodyMeasurementsCreated, skipped.BodyMeasurementsSkipped), Is.EqualTo((0, 2)));
		Assert.That((skipped.BirthdaysCreated, skipped.BirthdaysSkipped), Is.EqualTo((0, 2)));
		Assert.That((replaced.EntriesReplaced, replaced.TodosReplaced, replaced.WorkoutsReplaced, replaced.BodyMeasurementsReplaced, replaced.BirthdaysReplaced),
			Is.EqualTo((3, 2, 2, 2, 2)));
		Assert.That(Json(await new DataService(NewContext()).ExportAsync(null, null)), Is.EqualTo(Json(export)));
	}

	[Test]
	public async Task Only_the_chosen_period_of_the_file_is_imported()
	{
		await SeedAsync();
		var export = await Service.ExportAsync(null, null);
		await TestDatabase.ResetAsync();

		var result = await new DataService(NewContext()).ImportAsync(new ImportRequest(export, D("2026-06-02"), D("2026-06-30"), false));

		Assert.That(result.EntriesCreated, Is.EqualTo(2));
		Assert.That(result.WorkoutsCreated, Is.EqualTo(1));
		Assert.That(result.BodyMeasurementsCreated, Is.EqualTo(1));
		// To-dos, workout types and birthdays are always imported, whatever the period.
		Assert.That(result.TodosCreated, Is.EqualTo(2));
		Assert.That(result.BirthdaysCreated, Is.EqualTo(2));
	}

	[Test]
	public async Task A_birthday_whose_date_does_not_exist_is_skipped()
	{
		var export = await Service.ExportAsync(null, null);
		var file = export with { Birthdays = [new ExportBirthday("Not leap", 2, 29, 2001, null, DateTime.UtcNow)] };

		var result = await new DataService(NewContext()).ImportAsync(new ImportRequest(file, null, null, false));

		Assert.That((result.BirthdaysCreated, result.BirthdaysSkipped), Is.EqualTo((0, 1)));
	}

	[Test]
	public async Task A_habit_with_the_same_name_and_another_tracking_type_is_not_imported()
	{
		await SeedAsync();
		var export = await Service.ExportAsync(null, null);
		await TestDatabase.ResetAsync();
		await new HabitService(NewContext()).CreateAsync(new CreateHabitRequest("steps", null, TrackingType.Binary, null, null));

		var result = await new DataService(NewContext()).ImportAsync(new ImportRequest(export, null, null, false));

		Assert.That(result.HabitsWithOtherType, Is.EqualTo(new[] { "Steps" }));
		Assert.That(result.HabitsCreated, Is.EqualTo(1));
	}

	// Two habits (Steps with two entries, Gym with one), two to-dos, one workout type with two workouts,
	// one body measure with two measurements, two birthdays. Dates on 1.6.2026 and later in June.
	private async Task SeedAsync()
	{
		var habits = new HabitService(NewContext());
		var steps = await habits.CreateAsync(new CreateHabitRequest("Steps", null, TrackingType.Quantified, 10000, "steps"));
		var gym = await habits.CreateAsync(new CreateHabitRequest("Gym", "Weights", TrackingType.Binary, null, null,
			GoalDirection.AtLeast, 3, UsesLabels: true));
		await habits.LogEntryAsync(steps.Id, new LogEntryRequest(D("2026-06-01"), 12000, "Hike"));
		await habits.LogEntryAsync(steps.Id, new LogEntryRequest(D("2026-06-02"), 8000.5m, null));
		await habits.LogEntryAsync(gym.Id, new LogEntryRequest(D("2026-06-03"), null, null, ["Push"]));

		var todos = new TodoService(NewContext());
		await todos.CreateAsync(new CreateTodoRequest("Pay rent", "Before the 5th", TodoPriority.High, D("2026-07-05")));
		var done = await todos.CreateAsync(new CreateTodoRequest("Call mum", null));
		await todos.SetCompletedAsync(done.Id, true);

		var workouts = new WorkoutService(NewContext());
		var push = await workouts.CreateTypeAsync(new CreateWorkoutTypeRequest("Push", WorkoutKind.Strength, [MuscleGroup.Chest]));
		await workouts.LogWorkoutAsync(new LogWorkoutRequest(D("2026-06-01"), push.Id, 60, "Heavy"));
		await workouts.LogWorkoutAsync(new LogWorkoutRequest(D("2026-06-03"), push.Id));

		var body = new BodyService(NewContext());
		var weight = await body.CreateMeasureAsync(new CreateBodyMeasureRequest("Weight", "kg", BodyGoal.Decrease, 80));
		await body.LogMeasurementsAsync(new LogMeasurementsRequest(D("2026-06-01"), [new(weight.Id, 84.2m, "Morning")]));
		await body.LogMeasurementsAsync(new LogMeasurementsRequest(D("2026-06-15"), [new(weight.Id, 83.6m)]));

		var birthdays = new BirthdayService(NewContext());
		await birthdays.CreateAsync(new CreateBirthdayRequest("Anna", 3, 14, 1990, "Books"));
		await birthdays.CreateAsync(new CreateBirthdayRequest("Marko", 2, 29, null, null));
	}

	// The export as JSON without the export time, for comparing two exports.
	private static string Json(DataExport export) => JsonSerializer.Serialize(export with { ExportedAt = default });
}
