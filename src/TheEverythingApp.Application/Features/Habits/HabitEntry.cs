namespace TheEverythingApp.Application.Features.Habits;

public class HabitEntry
{
	public int Id { get; private set; }
	public int HabitId { get; set; }
	public DateOnly CompletedAt { get; set; }
	public decimal? ActualValue { get; set; }
	public string? Notes { get; set; }
	public List<string> Labels { get; set; } = [];

	// False records explicitly that a Binary habit was not done that day. Quantified entries are always done.
	public bool IsDone { get; set; } = true;

	public Habit Habit { get; set; } = null!;
}
