using System.Net;
using System.Net.Http.Json;
using Api.Models;
using TUnit.Core;

namespace TUnitTests;

[ClassDataSource<TodoApiFactory>]
public class GetAllTodosTests(TodoApiFactory factory)
{
    [Test]
    public async Task GetAll_WindowZero_Returns50TodosInOrder()
    {
        var seeded = Enumerable.Range(1, 60)
            .Select(i => new Todo($"Todo {i}", $"Description {i}"))
            .ToArray();
        factory.Seed(seeded);

        using var client = factory.CreateClient();
        var response = await client.GetAsync("/api/all/0");
        var body = await response.Content.ReadFromJsonAsync<Todo[]>();

        var expectedIds = seeded.Take(50).Select(t => t.Id).ToArray();
        var actualIds = body!.Select(t => t.Id).ToArray();

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(actualIds.Length).IsEqualTo(expectedIds.Length);
        for (var i = 0; i < actualIds.Length; i++)
            await Assert.That(actualIds[i]).IsEqualTo(expectedIds[i]);
    }

    [Test]
    public async Task GetAll_WindowBeyondData_Returns200WithEmptyList()
    {
        factory.Seed(new Todo("Lonely todo", "Only one in the database"));

        using var client = factory.CreateClient();
        var response = await client.GetAsync("/api/all/10");
        var body = await response.Content.ReadFromJsonAsync<Todo[]>();

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(body).IsNotNull();
        await Assert.That(body!.Length).IsEqualTo(0);
    }
}
