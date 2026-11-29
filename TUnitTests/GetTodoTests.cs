using System.Net;
using System.Net.Http.Json;
using Api.Models;
using TUnit.Core;

namespace TUnitTests;

[ClassDataSource<TodoApiFactory>]
public class GetTodoTests(TodoApiFactory factory)
{
    [Test]
    public async Task Get_ExistingTodo_Returns200WithBody()
    {
        var seeded = new Todo("Buy milk", "2% fat, one litre");
        factory.Seed(seeded);

        using var client = factory.CreateClient();
        var response = await client.GetAsync($"/api/{seeded.Id}");
        var body = await response.Content.ReadFromJsonAsync<Todo>();

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(body).IsNotNull();
        await Assert.That(body!.Id).IsEqualTo(seeded.Id);
        await Assert.That(body.Title).IsEqualTo(seeded.Title);
        await Assert.That(body.Description).IsEqualTo(seeded.Description);
    }

    [Test]
    public async Task Get_UnknownTodo_Returns204()
    {
        using var client = factory.CreateClient();
        var response = await client.GetAsync($"/api/{Guid.NewGuid()}");

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NoContent);
    }
}
