using Microsoft.EntityFrameworkCore;
using TheEverythingApp.Application.Features.Auth;
using TheEverythingApp.Application.Features.Birthdays;
using TheEverythingApp.Application.Features.Body;
using TheEverythingApp.Application.Features.Habits;
using TheEverythingApp.Application.Features.Todos;
using TheEverythingApp.Application.Features.Workouts;

namespace TheEverythingApp.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
	public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
	{
	}

	public DbSet<User> Users => Set<User>();
	public DbSet<Habit> Habits => Set<Habit>();
	public DbSet<HabitEntry> HabitEntries => Set<HabitEntry>();
	public DbSet<TodoItem> TodoItems => Set<TodoItem>();
	public DbSet<WorkoutType> WorkoutTypes => Set<WorkoutType>();
	public DbSet<Workout> Workouts => Set<Workout>();
	public DbSet<BodyMeasure> BodyMeasures => Set<BodyMeasure>();
	public DbSet<BodyMeasurement> BodyMeasurements => Set<BodyMeasurement>();
	public DbSet<Birthday> Birthdays => Set<Birthday>();

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		base.OnModelCreating(modelBuilder);
		modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
	}
}
