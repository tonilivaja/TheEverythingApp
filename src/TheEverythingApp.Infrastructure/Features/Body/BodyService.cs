using Microsoft.EntityFrameworkCore;
using TheEverythingApp.Application.Common;
using TheEverythingApp.Application.Features.Body;
using TheEverythingApp.Contracts.Features.Body;
using TheEverythingApp.Infrastructure.Persistence;

namespace TheEverythingApp.Infrastructure.Features.Body;

public class BodyService : IBodyService
{
	private readonly AppDbContext _context;

	public BodyService(AppDbContext context)
	{
		_context = context;
	}

	// ── MEASURES ──────────────────────────────────────────────────────────────

	public async Task<IEnumerable<BodyMeasureResponse>> GetMeasuresAsync(bool includeInactive)
	{
		var query = _context.BodyMeasures.AsNoTracking();
		if (!includeInactive)
			query = query.Where(m => m.IsActive);

		var measures = await query.OrderBy(m => m.CreatedAt).ThenBy(m => m.Id).ToListAsync();
		var counts = await _context.BodyMeasurements
			.GroupBy(x => x.BodyMeasureId)
			.Select(g => new { g.Key, Count = g.Count() })
			.ToDictionaryAsync(x => x.Key, x => x.Count);
		return measures.Select(m => ToMeasureResponse(m, counts.GetValueOrDefault(m.Id)));
	}

	public async Task<BodyMeasureResponse?> GetMeasureAsync(int id)
	{
		var measure = await _context.BodyMeasures.AsNoTracking().SingleOrDefaultAsync(m => m.Id == id);
		if (measure is null)
			return null;

		return ToMeasureResponse(measure, await CountAsync(id));
	}

	public async Task<BodyMeasureResponse> CreateMeasureAsync(CreateBodyMeasureRequest request)
	{
		var name = request.Name.Trim();
		await EnsureUniqueNameAsync(name, null);

		var measure = new BodyMeasure
		{
			Name = name,
			Unit = request.Unit.Trim(),
			Goal = Enum.IsDefined(request.Goal) ? request.Goal : BodyGoal.None,
		};
		measure.TargetValue = measure.Goal == BodyGoal.None ? null : request.TargetValue;

		_context.BodyMeasures.Add(measure);
		await _context.SaveChangesAsync();
		return ToMeasureResponse(measure, 0);
	}

	public async Task<BodyMeasureResponse?> UpdateMeasureAsync(int id, UpdateBodyMeasureRequest request)
	{
		var measure = await _context.BodyMeasures.SingleOrDefaultAsync(m => m.Id == id);
		if (measure is null)
			return null;

		var name = request.Name.Trim();
		await EnsureUniqueNameAsync(name, id);

		measure.Name = name;
		measure.Unit = request.Unit.Trim();
		measure.Goal = Enum.IsDefined(request.Goal) ? request.Goal : BodyGoal.None;
		measure.TargetValue = measure.Goal == BodyGoal.None ? null : request.TargetValue;
		measure.IsActive = request.IsActive;

		await _context.SaveChangesAsync();
		return ToMeasureResponse(measure, await CountAsync(id));
	}

	public async Task<bool> DeleteMeasureAsync(int id)
	{
		var measure = await _context.BodyMeasures.SingleOrDefaultAsync(m => m.Id == id);
		if (measure is null)
			return false;

		_context.BodyMeasures.Remove(measure);
		await _context.SaveChangesAsync();
		return true;
	}

	// ── MEASUREMENTS ──────────────────────────────────────────────────────────

	public async Task<IEnumerable<BodyMeasurementResponse>> GetMeasurementsAsync(DateOnly? from, DateOnly? to, int? measureId)
	{
		var query = _context.BodyMeasurements.AsNoTracking();
		if (from.HasValue)
			query = query.Where(x => x.Date >= from.Value);
		if (to.HasValue)
			query = query.Where(x => x.Date <= to.Value);
		if (measureId.HasValue)
			query = query.Where(x => x.BodyMeasureId == measureId.Value);

		var measurements = await query.OrderByDescending(x => x.Date).ThenBy(x => x.BodyMeasureId).ToListAsync();
		return measurements.Select(ToResponse);
	}

	public async Task<BodyMeasurementResponse?> GetMeasurementAsync(int id)
	{
		var measurement = await _context.BodyMeasurements.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
		return measurement is null ? null : ToResponse(measurement);
	}

	public async Task<IReadOnlyList<BodyMeasurementResponse>> LogMeasurementsAsync(LogMeasurementsRequest request)
	{
		var ids = request.Values.Select(v => v.MeasureId).ToList();
		if (ids.Distinct().Count() != ids.Count)
			throw new RuleViolationException("Each measure can have only one value per day.");

		var known = await _context.BodyMeasures.Where(m => ids.Contains(m.Id)).Select(m => m.Id).ToListAsync();
		if (known.Count != ids.Count)
			throw new RuleViolationException("A measure does not exist.");

		var existing = await _context.BodyMeasurements
			.Where(x => x.Date == request.Date && ids.Contains(x.BodyMeasureId))
			.ToDictionaryAsync(x => x.BodyMeasureId);

		var saved = new List<BodyMeasurement>();
		foreach (var value in request.Values)
		{
			if (!existing.TryGetValue(value.MeasureId, out var measurement))
			{
				measurement = new BodyMeasurement { BodyMeasureId = value.MeasureId, Date = request.Date };
				_context.BodyMeasurements.Add(measurement);
			}

			measurement.Value = value.Value;
			measurement.Notes = NormalizeNotes(value.Notes);
			saved.Add(measurement);
		}

		await _context.SaveChangesAsync();
		return saved.Select(ToResponse).ToList();
	}

	public async Task<BodyMeasurementResponse?> UpdateMeasurementAsync(int id, UpdateMeasurementRequest request)
	{
		var measurement = await _context.BodyMeasurements.SingleOrDefaultAsync(x => x.Id == id);
		if (measurement is null)
			return null;

		if (request.Date != measurement.Date && await _context.BodyMeasurements.AnyAsync(x =>
				x.BodyMeasureId == measurement.BodyMeasureId && x.Date == request.Date))
			throw new RuleViolationException($"This measure already has a measurement on {request.Date:dd.MM.yyyy.}");

		measurement.Date = request.Date;
		measurement.Value = request.Value;
		measurement.Notes = NormalizeNotes(request.Notes);

		await _context.SaveChangesAsync();
		return ToResponse(measurement);
	}

	public async Task<bool> DeleteMeasurementAsync(int id)
	{
		var measurement = await _context.BodyMeasurements.SingleOrDefaultAsync(x => x.Id == id);
		if (measurement is null)
			return false;

		_context.BodyMeasurements.Remove(measurement);
		await _context.SaveChangesAsync();
		return true;
	}

	// ── HELPERS ───────────────────────────────────────────────────────────────

	private Task<int> CountAsync(int measureId) =>
		_context.BodyMeasurements.CountAsync(x => x.BodyMeasureId == measureId);

	private async Task EnsureUniqueNameAsync(string name, int? exceptId)
	{
		var lower = name.ToLower();
		if (await _context.BodyMeasures.AnyAsync(m => m.Name.ToLower() == lower && m.Id != exceptId))
			throw new RuleViolationException($"A measure named '{name}' already exists.");
	}

	private static string? NormalizeNotes(string? notes) =>
		string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();

	private static BodyMeasureResponse ToMeasureResponse(BodyMeasure m, int count) =>
		new(m.Id, m.Name, m.Unit, m.Goal, m.TargetValue, m.IsActive, m.CreatedAt, count);

	private static BodyMeasurementResponse ToResponse(BodyMeasurement x) =>
		new(x.Id, x.BodyMeasureId, x.Date, x.Value, x.Notes, x.CreatedAt);
}
