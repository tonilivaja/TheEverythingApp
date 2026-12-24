using Microsoft.EntityFrameworkCore;
using TheEverythingApp.Application.Common;
using TheEverythingApp.Application.Features.Workouts;
using TheEverythingApp.Contracts.Features.Workouts;
using TheEverythingApp.Infrastructure.Persistence;

namespace TheEverythingApp.Infrastructure.Features.Workouts;

public class WorkoutService : IWorkoutService
{
	private readonly AppDbContext _context;

	public WorkoutService(AppDbContext context)
	{
		_context = context;
	}

	// ── TYPES ─────────────────────────────────────────────────────────────────

	public async Task<IEnumerable<WorkoutTypeResponse>> GetTypesAsync(bool includeInactive)
	{
		var query = _context.WorkoutTypes.AsNoTracking();
		if (!includeInactive)
			query = query.Where(t => t.IsActive);

		var types = await query.OrderBy(t => t.Name).ToListAsync();
		var counts = await WorkoutCountsAsync();
		return types.Select(t => ToTypeResponse(t, counts.GetValueOrDefault(t.Id)));
	}

	public async Task<WorkoutTypeResponse?> GetTypeAsync(int id)
	{
		var type = await _context.WorkoutTypes.AsNoTracking().SingleOrDefaultAsync(t => t.Id == id);
		if (type is null)
			return null;

		var count = await _context.Workouts.CountAsync(w => w.WorkoutTypeId == id);
		return ToTypeResponse(type, count);
	}

	public async Task<WorkoutTypeResponse> CreateTypeAsync(CreateWorkoutTypeRequest request)
	{
		var name = request.Name.Trim();
		await EnsureUniqueNameAsync(name, null);

		var type = new WorkoutType
		{
			Name = name,
			Kind = request.Kind,
			MuscleGroups = NormalizeMuscleGroups(request.MuscleGroups)
		};

		_context.WorkoutTypes.Add(type);
		await _context.SaveChangesAsync();
		return ToTypeResponse(type, 0);
	}

	public async Task<WorkoutTypeResponse?> UpdateTypeAsync(int id, UpdateWorkoutTypeRequest request)
	{
		var type = await _context.WorkoutTypes.SingleOrDefaultAsync(t => t.Id == id);
		if (type is null)
			return null;

		var name = request.Name.Trim();
		await EnsureUniqueNameAsync(name, id);

		type.Name = name;
		type.Kind = request.Kind;
		type.MuscleGroups = NormalizeMuscleGroups(request.MuscleGroups);
		type.IsActive = request.IsActive;

		await _context.SaveChangesAsync();
		var count = await _context.Workouts.CountAsync(w => w.WorkoutTypeId == id);
		return ToTypeResponse(type, count);
	}

	public async Task<bool> DeleteTypeAsync(int id)
	{
		var type = await _context.WorkoutTypes.SingleOrDefaultAsync(t => t.Id == id);
		if (type is null)
			return false;

		if (await _context.Workouts.AnyAsync(w => w.WorkoutTypeId == id))
			throw new RuleViolationException("This workout type has workouts, so it cannot be deleted. Set it inactive instead.");

		_context.WorkoutTypes.Remove(type);
		await _context.SaveChangesAsync();
		return true;
	}

	// ── WORKOUTS ──────────────────────────────────────────────────────────────

	public async Task<IEnumerable<WorkoutResponse>> GetWorkoutsAsync(DateOnly? from, DateOnly? to, int? workoutTypeId)
	{
		var workouts = await Filter(from, to, workoutTypeId)
			.OrderByDescending(w => w.Date)
			.ThenByDescending(w => w.CreatedAt)
			.ToListAsync();

		return workouts.Select(ToResponse);
	}

	public async Task<WorkoutResponse?> GetWorkoutAsync(int id)
	{
		var workout = await _context.Workouts
			.AsNoTracking()
			.Include(w => w.WorkoutType)
			.SingleOrDefaultAsync(w => w.Id == id);

		return workout is null ? null : ToResponse(workout);
	}

	public async Task<WorkoutResponse> LogWorkoutAsync(LogWorkoutRequest request)
	{
		var type = await FindTypeAsync(request.WorkoutTypeId);

		var workout = new Workout
		{
			Date = request.Date,
			WorkoutType = type,
			DurationMinutes = request.DurationMinutes,
			Notes = NormalizeNotes(request.Notes)
		};

		_context.Workouts.Add(workout);
		await _context.SaveChangesAsync();
		return ToResponse(workout);
	}

	public async Task<WorkoutResponse?> UpdateWorkoutAsync(int id, UpdateWorkoutRequest request)
	{
		var workout = await _context.Workouts.SingleOrDefaultAsync(w => w.Id == id);
		if (workout is null)
			return null;

		workout.WorkoutType = await FindTypeAsync(request.WorkoutTypeId);
		workout.Date = request.Date;
		workout.DurationMinutes = request.DurationMinutes;
		workout.Notes = NormalizeNotes(request.Notes);

		await _context.SaveChangesAsync();
		return ToResponse(workout);
	}

	public async Task<bool> DeleteWorkoutAsync(int id)
	{
		var deleted = await _context.Workouts.Where(w => w.Id == id).ExecuteDeleteAsync();
		return deleted > 0;
	}

	// ── STATISTICS ────────────────────────────────────────────────────────────

	public async Task<WorkoutStatsResponse> GetStatsAsync(DateOnly? from, DateOnly? to, int? workoutTypeId)
	{
		var workouts = await Filter(from, to, workoutTypeId).ToListAsync();

		var byType = workouts
			// By id: without tracking, each workout has its own WorkoutType object.
			.GroupBy(w => w.WorkoutTypeId)
			.Select(g => new WorkoutTypeCount(g.Key, g.First().WorkoutType.Name, g.First().WorkoutType.Kind, g.Count(), g.Sum(w => w.DurationMinutes ?? 0)))
			.OrderByDescending(c => c.Workouts)
			.ThenBy(c => c.Name)
			.ToList();

		var byKind = Enum.GetValues<WorkoutKind>()
			.Select(kind => new WorkoutKindCount(kind, workouts.Count(w => w.WorkoutType.Kind == kind)))
			.ToList();

		var byMuscleGroup = Enum.GetValues<MuscleGroup>()
			.Select(muscle => new MuscleGroupCount(muscle, workouts.Count(w => w.WorkoutType.MuscleGroups.Contains(muscle))))
			.ToList();

		return new WorkoutStatsResponse(
			Workouts: workouts.Count,
			DaysWithWorkout: workouts.Select(w => w.Date).Distinct().Count(),
			TotalMinutes: workouts.Sum(w => w.DurationMinutes ?? 0),
			FirstDate: workouts.Count == 0 ? null : workouts.Min(w => w.Date),
			ByType: byType,
			ByKind: byKind,
			ByMuscleGroup: byMuscleGroup);
	}

	// ── HELPERS ───────────────────────────────────────────────────────────────

	private IQueryable<Workout> Filter(DateOnly? from, DateOnly? to, int? workoutTypeId)
	{
		var query = _context.Workouts.AsNoTracking().Include(w => w.WorkoutType).AsQueryable();
		if (from.HasValue)
			query = query.Where(w => w.Date >= from.Value);
		if (to.HasValue)
			query = query.Where(w => w.Date <= to.Value);
		if (workoutTypeId.HasValue)
			query = query.Where(w => w.WorkoutTypeId == workoutTypeId.Value);
		return query;
	}

	private async Task<WorkoutType> FindTypeAsync(int id) =>
		await _context.WorkoutTypes.SingleOrDefaultAsync(t => t.Id == id)
			?? throw new RuleViolationException("The workout type does not exist.");

	private async Task EnsureUniqueNameAsync(string name, int? exceptId)
	{
		var lower = name.ToLower();
		if (await _context.WorkoutTypes.AnyAsync(t => t.Name.ToLower() == lower && t.Id != exceptId))
			throw new RuleViolationException($"A workout type named '{name}' already exists.");
	}

	private async Task<Dictionary<int, int>> WorkoutCountsAsync() =>
		await _context.Workouts
			.GroupBy(w => w.WorkoutTypeId)
			.Select(g => new { g.Key, Count = g.Count() })
			.ToDictionaryAsync(x => x.Key, x => x.Count);

	// Without duplicates, in the order of the enum, so the list looks the same everywhere.
	private static List<MuscleGroup> NormalizeMuscleGroups(IEnumerable<MuscleGroup>? muscleGroups) =>
		(muscleGroups ?? []).Where(Enum.IsDefined).Distinct().Order().ToList();

	private static string? NormalizeNotes(string? notes) =>
		string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();

	private static WorkoutTypeResponse ToTypeResponse(WorkoutType t, int workoutCount) =>
		new(t.Id, t.Name, t.Kind, t.MuscleGroups, t.IsActive, t.CreatedAt, workoutCount);

	private static WorkoutResponse ToResponse(Workout w) =>
		new(w.Id, w.Date, w.WorkoutTypeId, w.WorkoutType.Name, w.WorkoutType.Kind, w.WorkoutType.MuscleGroups,
			w.DurationMinutes, w.Notes, w.CreatedAt);
}
