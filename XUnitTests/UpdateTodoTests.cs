using System.Net;
using System.Net.Http.Json;
using Api.Models;

namespace XUnitTests;

/// <summary>[PATCH] /api/{guid} — update an element</summary>
public class UpdateTodoTests : IDisposable
{
    private readonly TodoApiFactory _factory = new();
    private readonly HttpClient _client;

    public UpdateTodoTests()
    {
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task Update_ExistingTodo_Returns200WithUpdatedValues()
    {
        var seeded = new Todo("Old title", "Old description");
        _factory.Seed(seeded);
        var update = new Todo("New title", "New description");

        var response = await _client.PatchAsJsonAsync($"/api/{seeded.Id}", update);
        var body = await response.Content.ReadFromJsonAsync<Todo>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(seeded.Id, body.Id);
        Assert.Equal("New title", body.Title);
        Assert.Equal("New description", body.Description);
    }

    [Fact]
    public async Task Update_UnknownTodo_Returns204()
    {
        var update = new Todo("New title", "New description");

        var response = await _client.PatchAsJsonAsync($"/api/{Guid.NewGuid()}", update);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
