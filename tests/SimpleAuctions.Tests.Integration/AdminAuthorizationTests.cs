using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SimpleAuctions.Tests.Integration;

public class AdminAuthorizationTests : IClassFixture<MySqlFixture>,
    IAsyncLifetime, IDisposable
{
    private readonly MySqlFixture db;
    private readonly WebApplicationFactory<Program> factory;

    public AdminAuthorizationTests(MySqlFixture db)
    {
        this.db = db;

        factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");

                builder.UseSetting(
                    "ConnectionStrings:AuktionerDatabase",
                    db.ConnectionString);
            });
    }

    public Task InitializeAsync() => db.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => factory.Dispose();

    private async Task<HttpClient> LoginAsync(
        string email, string password)
    {
       var client = factory.CreateClient(
    new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost")
    });

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { Email = email, Password = password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return client;
    }

    // Test 1: No authenticated session.
    [Fact]
    public async Task AdminEndpoint_WithoutLogin_Returns401()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/admin");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    // Test 2: Authenticated as a normal user.
    [Fact]
    public async Task AdminEndpoint_NormalUser_Returns403()
    {
        using var client = await LoginAsync(
            "user@example.test",
            "UserPassword123!");

        var response = await client.GetAsync("/api/admin");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    // Test 3: Authenticated as an admin.
    [Fact]
    public async Task AdminEndpoint_AdminUser_Returns200()
    {
        using var client = await LoginAsync(
            "admin@example.test",
            "AdminPassword123!");

        var response = await client.GetAsync("/api/admin");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }
}