using Api.Data;
using Api.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace XUnitTests;

/// <summary>
/// Boots the real API in-process, but replaces the production SQLite
/// DatabaseContext with an EF Core InMemory database.
///
/// Lifecycle: each test creates one factory instance in its constructor
/// (xUnit instantiates the test class once per test method). The unique
/// database name guarantees a brand-new, empty database per test, so
/// isolation comes from construction rather than cleanup. Disposing the
/// factory in Dispose() tears the whole environment down.
/// </summary>
public class TodoApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = Guid.NewGuid().ToString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Makes Program.cs skip its own Sqlite registration (EF Core tolerates
        // only one provider per service collection).
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // Register the InMemory provider, unique to this factory instance.
            services.AddDbContext<DatabaseContext>(options =>
                options.UseInMemoryDatabase(_databaseName));
        });
    }

    /// <summary>Seeds the test database through the app's own DI container.</summary>
    public void Seed(params Todo[] todos)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
        db.Todos.AddRange(todos);
        db.SaveChanges();
    }

}
