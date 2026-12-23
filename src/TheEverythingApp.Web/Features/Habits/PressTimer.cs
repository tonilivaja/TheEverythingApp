namespace TheEverythingApp.Web.Features.Habits;

// Tells a tap on a day cell from a press and hold: the time from pointerdown to click.
// iPhone Safari sends no contextmenu event for a long touch, so the time is measured instead.
public sealed class PressTimer
{
	private static readonly TimeSpan LongPress = TimeSpan.FromMilliseconds(500);
	private DateTime? _down;

	public void Down() => _down = DateTime.UtcNow;

	// True when the pointer was held for at least 500 ms. Reading it resets the timer.
	public bool TakeLong()
	{
		var isLong = _down is { } down && DateTime.UtcNow - down >= LongPress;
		_down = null;
		return isLong;
	}
}
