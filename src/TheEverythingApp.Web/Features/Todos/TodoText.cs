using TheEverythingApp.Contracts.Features.Todos;
using TheEverythingApp.Web.Features.Habits;

namespace TheEverythingApp.Web.Features.Todos;

public static class TodoText
{
	public static string Date(DateOnly date) => HabitText.Date(date);

	// The local date of a UTC time, such as CompletedAt.
	public static string Date(DateTime utc) => Date(DateOnly.FromDateTime(utc.ToLocalTime()));

	// For example "Overdue by 2 days", "Due today", "Due in 3 days".
	public static string Due(DateOnly due, DateOnly today)
	{
		var days = due.DayNumber - today.DayNumber;
		return days switch
		{
			< -1 => $"Overdue by {-days} days",
			-1 => "Overdue by 1 day",
			0 => "Due today",
			1 => "Due tomorrow",
			_ => $"Due in {days} days"
		};
	}

	public static string DueClass(DateOnly due, DateOnly today) =>
		due < today ? "todo-due overdue" : due == today ? "todo-due due-today" : "todo-due";

	public static string Priority(TodoPriority priority) => priority switch
	{
		TodoPriority.High => "High",
		TodoPriority.Low => "Low",
		_ => "Medium"
	};

	public static string PriorityClass(TodoPriority priority) => priority switch
	{
		TodoPriority.High => "status status-red",
		TodoPriority.Low => "badge",
		_ => "status status-neutral"
	};
}
