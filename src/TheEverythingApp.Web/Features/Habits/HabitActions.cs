using MudBlazor;
using TheEverythingApp.Contracts.Features.Habits;

namespace TheEverythingApp.Web.Features.Habits;

public static class HabitActions
{
	public static Task<bool?> ConfirmDeleteAsync(IDialogService dialogs, HabitResponse habit) =>
		dialogs.ShowMessageBoxAsync(
			"Delete habit",
			$"Delete '{habit.Name}' and all its entries? This cannot be undone. To keep the history, edit the habit and turn off Active instead.",
			yesText: "Delete",
			cancelText: "Cancel");
}
