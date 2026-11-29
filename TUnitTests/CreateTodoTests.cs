using System.Net;
using Api.Models;

namespace TUnitTests;

[ClassDataSource<TodoApiFactory>]
public class CreateTodoTests(TodoApiFactory factory)
{
    [Test]
    public async Task Create_ValidTodo_Returns200AndPersists()
    {
        var todo = new Todo("Write tests", "Happy path for POST /api/new");

        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/new", todo);
        var body = await response.Content.ReadFromJsonAsync<Todo>();

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(body).IsNotNull();
        await Assert.That(body!.Id).IsEqualTo(todo.Id);
        await Assert.That(body.Title).IsEqualTo(todo.Title);

        var check = await client.GetAsync($"/api/{todo.Id}");
        var persisted = await check.Content.ReadFromJsonAsync<Todo>();
        await Assert.That(check.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(persisted).IsNotNull();
        await Assert.That(persisted!.Id).IsEqualTo(todo.Id);
    }

    [Test]
    public async Task Create_TitleTooLong_Returns400()
    {
        var invalid = new Todo(new string('a', 101), "Title exceeds the limit");

        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/new", invalid);

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.BadRequest);
    }
}
