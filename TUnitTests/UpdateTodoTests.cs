using System.Net;
using System.Net.Http.Json;
using Api.Models;
using TUnit.Core;

namespace TUnitTests;

[ClassDataSource<TodoApiFactory>]
public class UpdateTodoTests(TodoApiFactory factory)
{
    [Test]
    public async Task Update_ExistingTodo_Returns200WithUpdatedValues()
    {
        var seeded = new Todo("Old title", "Old description");
        factory.Seed(seeded);
        var update = new Todo("New title", "New description");

        using var client = factory.CreateClient();
        var response = await client.PatchAsJsonAsync($"/api/{seeded.Id}", update);
        var body = await response.Content.ReadFromJsonAsync<Todo>();

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(body).IsNotNull();
        await Assert.That(body!.Id).IsEqualTo(seeded.Id);
        await Assert.That(body.Title).IsEqualTo("New title");
        await Assert.That(body.Description).IsEqualTo("New description");
    }

    [Test]
    public async Task Update_UnknownTodo_Returns204()
    {
        var update = new Todo("New title", "New description");

        using var client = factory.CreateClient();
        var response = await client.PatchAsJsonAsync($"/api/{Guid.NewGuid()}", update);

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NoContent);
    }
}
