using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using TheEverythingApp.Infrastructure.Persistence;

namespace TheEverythingApp.Tests.Integration;

// Runs once for all tests in this namespace: starts a PostgreSQL container in Docker and applies the migrations.
// The container has a random port and is deleted after the run, so the app's own database is never used.
[SetUpFixture]
public class TestDatabase
{
	private static PostgreSqlContainer? _container;

	public static string ConnectionString =>
		_container?.GetConnectionString() ?? throw new InvalidOperationException("The test database is not running.");

	[OneTimeSetUp]
	public async Task StartAsync()
	{
		_container = new PostgreSqlBuilder("postgres:17").Build();
		await _container.StartAsync();

		await using var context = CreateContext();
		await context.Database.MigrateAsync();
	}

	[OneTimeTearDown]
	public async Task StopAsync()
	{
		if (_container is not null)
			await _container.DisposeAsync();
	}

	public static AppDbContext CreateContext() =>
		new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(ConnectionString).Options);

	// Empties every table and resets the ids, so each test starts with an empty database.
	public static async Task ResetAsync()
	{
		await using var context = CreateContext();
		var tables = context.Model.GetEntityTypes()
			.Select(e => e.GetTableName())
			.OfType<string>()
			.Distinct()
			.Select(name => $"\"{name}\"");
		// The table names come from the EF Core model, not from input.
		var sql = "TRUNCATE TABLE " + string.Join(", ", tables) + " RESTART IDENTITY CASCADE";
		await context.Database.ExecuteSqlRawAsync(sql);
	}
}
