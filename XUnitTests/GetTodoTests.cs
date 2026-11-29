using System.Net;
using System.Net.Http.Json;
using Api.Models;

namespace XUnitTests;

/// <summary>[GET] /api/{guid} — get an element</summary>
public class GetTodoTests : IDisposable
{
    private readonly TodoApiFactory _factory = new();
    private readonly HttpClient _client;

    public GetTodoTests()
    {
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task Get_ExistingTodo_Returns200WithBody()
    {
        var seeded = new Todo("Buy milk", "2% fat, one litre");
        _factory.Seed(seeded);

        var response = await _client.GetAsync($"/api/{seeded.Id}");
        var body = await response.Content.ReadFromJsonAsync<Todo>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(seeded.Id, body.Id);
        Assert.Equal(seeded.Title, body.Title);
        Assert.Equal(seeded.Description, body.Description);
    }

    [Fact]
    public async Task Get_UnknownTodo_Returns204()
    {
        var response = await _client.GetAsync($"/api/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
