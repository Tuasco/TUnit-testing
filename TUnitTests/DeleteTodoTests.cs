using System.Net;
using System.Net.Http.Json;
using Api.Models;
using TUnit.Core;

namespace TUnitTests;

[ClassDataSource<TodoApiFactory>]
public class DeleteTodoTests(TodoApiFactory factory)
{
    [Test]
    public async Task Delete_ExistingTodo_Returns200AndRemovesIt()
    {
        var seeded = new Todo("Doomed todo", "About to be deleted");
        factory.Seed(seeded);

        using var client = factory.CreateClient();
        var response = await client.DeleteAsync($"/api/{seeded.Id}");
        var body = await response.Content.ReadFromJsonAsync<Todo>();

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(body).IsNotNull();
        await Assert.That(body!.Id).IsEqualTo(seeded.Id);

        var check = await client.GetAsync($"/api/{seeded.Id}");
        await Assert.That(check.StatusCode).IsEqualTo(HttpStatusCode.NoContent);
    }

    [Test]
    public async Task Delete_UnknownTodo_Returns204()
    {
        using var client = factory.CreateClient();
        var response = await client.DeleteAsync($"/api/{Guid.NewGuid()}");

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NoContent);
    }
}
