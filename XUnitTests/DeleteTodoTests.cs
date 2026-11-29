using System.Net;
using System.Net.Http.Json;
using Api.Models;

namespace XUnitTests;

/// <summary>[DELETE] /api/{guid} — remove an element</summary>
public class DeleteTodoTests : IDisposable
{
    private readonly TodoApiFactory _factory = new();
    private readonly HttpClient _client;

    public DeleteTodoTests()
    {
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task Delete_ExistingTodo_Returns200AndRemovesIt()
    {
        var seeded = new Todo("Doomed todo", "About to be deleted");
        _factory.Seed(seeded);

        var response = await _client.DeleteAsync($"/api/{seeded.Id}");
        var body = await response.Content.ReadFromJsonAsync<Todo>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(seeded.Id, body.Id);

        // Verify it is actually gone.
        var check = await _client.GetAsync($"/api/{seeded.Id}");
        Assert.Equal(HttpStatusCode.NoContent, check.StatusCode);
    }

    [Fact]
    public async Task Delete_UnknownTodo_Returns204()
    {
        var response = await _client.DeleteAsync($"/api/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
