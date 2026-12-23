using TheEverythingApp.Contracts.Features.Body;

namespace TheEverythingApp.Application.Features.Body;

public interface IBodyService
{
	// ── Measures ──
	// In the order they were created.
	Task<IEnumerable<BodyMeasureResponse>> GetMeasuresAsync(bool includeInactive);
	Task<BodyMeasureResponse?> GetMeasureAsync(int id);
	// Throws InvalidOperationException when another measure has the same name (ignoring case).
	Task<BodyMeasureResponse> CreateMeasureAsync(CreateBodyMeasureRequest request);
	// Null when the measure does not exist. Throws InvalidOperationException when another measure has the same name.
	Task<BodyMeasureResponse?> UpdateMeasureAsync(int id, UpdateBodyMeasureRequest request);
	// Deletes the measure and its measurements. False when the measure does not exist.
	Task<bool> DeleteMeasureAsync(int id);

	// ── Measurements ──
	// Newest first; both dates included, null means no limit.
	Task<IEnumerable<BodyMeasurementResponse>> GetMeasurementsAsync(DateOnly? from, DateOnly? to, int? measureId);
	Task<BodyMeasurementResponse?> GetMeasurementAsync(int id);
	// Creates or replaces one measurement per value. Throws InvalidOperationException when a measure does not exist
	// or is named twice.
	Task<IReadOnlyList<BodyMeasurementResponse>> LogMeasurementsAsync(LogMeasurementsRequest request);
	// Null when the measurement does not exist. Throws InvalidOperationException when the measure already has
	// another measurement on the new date.
	Task<BodyMeasurementResponse?> UpdateMeasurementAsync(int id, UpdateMeasurementRequest request);
	Task<bool> DeleteMeasurementAsync(int id);
}
