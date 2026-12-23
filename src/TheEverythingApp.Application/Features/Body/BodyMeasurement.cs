namespace TheEverythingApp.Application.Features.Body;

public class BodyMeasurement
{
	public int Id { get; private set; }
	public int BodyMeasureId { get; set; }
	public BodyMeasure BodyMeasure { get; set; } = null!;
	public DateOnly Date { get; set; }
	public decimal Value { get; set; }
	public string? Notes { get; set; }
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
