using System.Net;
using Api.Models;

namespace XUnitTests;

/// <summary>[POST] /api/new — create an element</summary>
public class CreateTodoTests : IDisposable
{
    private readonly TodoApiFactory _factory = new();
    private readonly HttpClient _client;

    public CreateTodoTests()
    {
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task Create_ValidTodo_Returns200AndPersists()
    {
        var todo = new Todo("Write tests", "Happy path for POST /api/new");

        var response = await _client.PostAsJsonAsync("/api/new", todo);
        var body = await response.Content.ReadFromJsonAsync<Todo>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(todo.Id, body.Id);
        Assert.Equal(todo.Title, body.Title);

        // Verify it was actually persisted.
        var check = await _client.GetAsync($"/api/{todo.Id}");
        var persisted = await check.Content.ReadFromJsonAsync<Todo>();
        Assert.Equal(HttpStatusCode.OK, check.StatusCode);
        Assert.NotNull(persisted);
        Assert.Equal(todo.Id, persisted.Id);
    }

    [Fact]
    public async Task Create_TitleTooLong_Returns400()
    {
        // [MaxLength(100)] on Title is enforced by automatic model validation.
        var invalid = new Todo(new string('a', 101), "Title exceeds the limit");
        var response = await _client.PostAsJsonAsync("/api/new", invalid);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
