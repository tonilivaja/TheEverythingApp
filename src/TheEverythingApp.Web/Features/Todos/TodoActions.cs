using MudBlazor;
using TheEverythingApp.Contracts.Features.Todos;

namespace TheEverythingApp.Web.Features.Todos;

public static class TodoActions
{
	public static Task<bool?> ConfirmDeleteAsync(IDialogService dialogs, TodoResponse todo) =>
		dialogs.ShowMessageBoxAsync(
			"Delete to-do",
			todo.ArchivedAt is null
				? $"Delete '{todo.Title}'? This cannot be undone. To keep it for a while, archive it instead."
				: $"Delete '{todo.Title}' now? This cannot be undone.",
			yesText: "Delete",
			cancelText: "Cancel");

	// High priority first, then the earliest deadline (none last), then the oldest.
	public static List<TodoResponse> ByPriority(IEnumerable<TodoResponse> todos) =>
		todos
			.OrderByDescending(t => t.Priority)
			.ThenBy(t => t.DueDate is null)
			.ThenBy(t => t.DueDate)
			.ThenBy(t => t.CreatedAt)
			.ToList();
}
