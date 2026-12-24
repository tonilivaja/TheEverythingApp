using TheEverythingApp.Infrastructure.Persistence;

namespace TheEverythingApp.Tests.Integration;

// Base class for tests of a service against the test database. Each test starts with empty tables.
// Db is the context the service under test uses; NewContext() gives a second one, for checking what was saved
// without the first context's tracked entities.
public abstract class DatabaseTest
{
	private readonly List<AppDbContext> _contexts = [];

	protected AppDbContext Db { get; private set; } = null!;

	[SetUp]
	public async Task ResetDatabaseAsync()
	{
		await TestDatabase.ResetAsync();
		Db = NewContext();
	}

	[TearDown]
	public async Task DisposeContextsAsync()
	{
		foreach (var context in _contexts)
			await context.DisposeAsync();
		_contexts.Clear();
	}

	protected AppDbContext NewContext()
	{
		var context = TestDatabase.CreateContext();
		_contexts.Add(context);
		return context;
	}
}
