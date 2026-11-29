using System.Net;
using System.Net.Http.Json;
using Api.Models;

namespace XUnitTests;

/// <summary>[GET] /api/all/{window} — list elements</summary>
public class GetAllTodosTests : IDisposable
{
    private readonly TodoApiFactory _factory = new();
    private readonly HttpClient _client;

    public GetAllTodosTests()
    {
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task GetAll_WindowZero_Returns50TodosInOrder()
    {
        var seeded = Enumerable.Range(1, 60)
            .Select(i => new Todo($"Todo {i}", $"Description {i}"))
            .ToArray();
        _factory.Seed(seeded);

        var response = await _client.GetAsync("/api/all/0");
        var body = await response.Content.ReadFromJsonAsync<Todo[]>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(50, body.Length);
        Assert.Equal(seeded.Take(50).Select(t => t.Id), body.Select(t => t.Id));
    }

    [Fact]
    public async Task GetAll_WindowBeyondData_Returns200WithEmptyList()
    {
        _factory.Seed(new Todo("Lonely todo", "Only one in the database"));

        var response = await _client.GetAsync("/api/all/10");
        var body = await response.Content.ReadFromJsonAsync<Todo[]>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Empty(body);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
