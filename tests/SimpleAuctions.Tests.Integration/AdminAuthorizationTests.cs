using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SimpleAuctions.Tests.Integration;

public class AdminAuthorizationTests(MySqlFixture db) : IClassFixture<MySqlFixture>,
    IAsyncLifetime, IDisposable
{
    private readonly WebApplicationFactory<Program> factory = new WebApplicationFactory<Program>()
        .WithWebHostBuilder(builder =>
        {
            var contentRoot = Path.GetFullPath(Path.Combine(
                AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

            builder.UseContentRoot(contentRoot);
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:AuctionDatabase", db.ConnectionString);
        });

    public Task InitializeAsync() => db.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => factory.Dispose();

    private async Task<HttpClient> LoginAsync(string email, string password)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { Email = email, Password = password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return client;
    }

    [Fact]
    public async Task AdminEndpoint_WithoutLogin_Returns401()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/admin");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AdminEndpoint_NormalUser_Returns403()
    {
        using var client = await LoginAsync("user@example.test", "UserPassword123!");

        var response = await client.GetAsync("/api/admin");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AdminEndpoint_AdminUser_Returns200()
    {
        using var client = await LoginAsync("admin@example.test", "AdminPassword123!");

        var response = await client.GetAsync("/api/admin");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
