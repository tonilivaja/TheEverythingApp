using TheEverythingApp.Contracts.Features.Body;

namespace TheEverythingApp.Application.Features.Body;

public class BodyMeasure
{
	public int Id { get; private set; }
	public string Name { get; set; } = string.Empty;
	public string Unit { get; set; } = string.Empty;
	public BodyGoal Goal { get; set; }
	public decimal? TargetValue { get; set; }
	public bool IsActive { get; set; } = true;
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

	public ICollection<BodyMeasurement> Measurements { get; set; } = [];
}
