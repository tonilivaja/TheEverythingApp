using MudBlazor;
using TheEverythingApp.Contracts.Features.Habits;
using TheEverythingApp.Web.Common;
using TheEverythingApp.Web.Features.Workouts;

namespace TheEverythingApp.Web.Features.Habits;

public static class HabitActions
{
	public static Task<bool?> ConfirmDeleteAsync(IDialogService dialogs, HabitResponse habit) =>
		dialogs.ShowMessageBoxAsync(
			"Delete habit",
			$"Delete '{habit.Name}' and all its entries? This cannot be undone. To keep the history, edit the habit and turn off Active instead.",
			yesText: "Delete",
			cancelText: "Cancel");

	// Opens the workout dialog for a new workout on the date. Returns true when a workout was saved.
	public static async Task<bool> LogWorkoutAsync(IDialogService dialogs, DateOnly date)
	{
		var parameters = new DialogParameters<WorkoutDialog> { { x => x.Workout, null }, { x => x.Date, date } };
		var dialog = await dialogs.ShowAsync<WorkoutDialog>($"Log workout: {HabitText.Date(date)}", parameters, DialogDefaults.Options);
		return await dialog.Result is { Canceled: false };
	}

	// A tap on a day cell in the month view or on the dashboard. A Binary habit without labels cycles at once:
	// empty → done (✓) → not done (✗) → empty. Everything else opens the entry dialog.
	// openDialog (press and hold, or right-click): always the entry dialog, so notes can be added to ✓ and ✗ too.
	// Returns true when the entry was changed. Throws ApiException when a call fails.
	public static async Task<bool> EditDayAsync(
		HabitsClient habits, IDialogService dialogs, HabitResponse habit, DateOnly date, HabitEntryResponse? entry, bool openDialog = false)
	{
		// The habit linked to workouts has no entries of its own: a tap logs a workout on that day.
		if (habit.LinkedToWorkouts)
			return await LogWorkoutAsync(dialogs, date);

		if (habit.TrackingType == TrackingType.Binary && !habit.UsesLabels && !openDialog)
		{
			if (entry is null)
				await habits.LogEntryAsync(habit.Id, new LogEntryRequest(date, null, null));
			else if (entry.IsDone)
				await habits.UpdateEntryAsync(habit.Id, entry.Id, new UpdateEntryRequest(null, entry.Notes, null, IsDone: false));
			else
				await habits.DeleteEntryAsync(habit.Id, entry.Id);
			return true;
		}

		var parameters = new DialogParameters<EntryDialog>
		{
			{ x => x.Habit, habit },
			{ x => x.Entry, entry },
			{ x => x.FixedDate, date },
			{ x => x.PrefillTarget, false }
		};
		var dialog = await dialogs.ShowAsync<EntryDialog>($"{habit.Name}: {HabitText.Date(date)}", parameters, DialogDefaults.Options);
		return await dialog.Result is { Canceled: false };
	}
}
