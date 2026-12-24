using Microsoft.EntityFrameworkCore;
using TheEverythingApp.Contracts.Features.Todos;
using TheEverythingApp.Infrastructure.Features.Todos;
using static TheEverythingApp.Tests.TestDates;

namespace TheEverythingApp.Tests.Integration;

public class TodoServiceTests : DatabaseTest
{
	private TodoService Service => new(Db);

	[Test]
	public async Task Open_todos_by_deadline_then_priority_and_completed_ones_last()
	{
		await Service.CreateAsync(new CreateTodoRequest("No deadline", null, TodoPriority.High));
		await Service.CreateAsync(new CreateTodoRequest("Later", null, TodoPriority.Low, Today.AddDays(5)));
		await Service.CreateAsync(new CreateTodoRequest("Soon, low", null, TodoPriority.Low, Today.AddDays(1)));
		await Service.CreateAsync(new CreateTodoRequest("Soon, high", null, TodoPriority.High, Today.AddDays(1)));
		var done = await Service.CreateAsync(new CreateTodoRequest("Done", null, TodoPriority.High, Today));
		await Service.SetCompletedAsync(done.Id, true);

		var titles = (await Service.GetAllAsync()).Select(t => t.Title);

		Assert.That(titles, Is.EqualTo(new[] { "Soon, high", "Soon, low", "Later", "No deadline", "Done" }));
	}

	[Test]
	public async Task Completing_again_keeps_the_first_completion_time()
	{
		var todo = await Service.CreateAsync(new CreateTodoRequest("Call", null));
		var first = await Service.SetCompletedAsync(todo.Id, true);

		var again = await Service.SetCompletedAsync(todo.Id, true);

		Assert.That(again!.CompletedAt, Is.EqualTo(first!.CompletedAt));
	}

	[Test]
	public async Task Archived_todos_are_deleted_after_seven_days_when_a_list_is_read()
	{
		var old = await Service.CreateAsync(new CreateTodoRequest("Old", null));
		var recent = await Service.CreateAsync(new CreateTodoRequest("Recent", null));
		var context = NewContext();
		(await context.TodoItems.SingleAsync(t => t.Id == old.Id)).ArchivedAt = DateTime.UtcNow.AddDays(-TodoResponse.ArchivedDaysKept - 1);
		(await context.TodoItems.SingleAsync(t => t.Id == recent.Id)).ArchivedAt = DateTime.UtcNow.AddDays(-TodoResponse.ArchivedDaysKept + 1);
		await context.SaveChangesAsync();

		var archived = await Service.GetArchivedAsync();

		Assert.That(archived.Select(t => t.Title), Is.EqualTo(new[] { "Recent" }));
		Assert.That(await NewContext().TodoItems.CountAsync(), Is.EqualTo(1));
	}

	[Test]
	public async Task Archive_completed_archives_only_completed_todos()
	{
		var done = await Service.CreateAsync(new CreateTodoRequest("Done", null));
		await Service.CreateAsync(new CreateTodoRequest("Open", null));
		await Service.SetCompletedAsync(done.Id, true);

		Assert.That(await Service.ArchiveCompletedAsync(), Is.EqualTo(1));
		Assert.That((await Service.GetAllAsync()).Select(t => t.Title), Is.EqualTo(new[] { "Open" }));
	}
}
