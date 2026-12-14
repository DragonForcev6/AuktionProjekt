using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.Tests.Integration;

// R-23: logga in med användare, mot hela API:et och en riktig databas
public class LoginWithUsernameTests : IClassFixture<MySqlFixture>, IAsyncLifetime, IDisposable
{
    private readonly MySqlFixture db;
    private readonly UserRepository users;
    private readonly WebApplicationFactory<Program> factory;

    public LoginWithUsernameTests(MySqlFixture db)
    {
        this.db = db;
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            { ["ConnectionStrings:AuctionDatabase"] = db.ConnectionString})
            .Build();
        users = new UserRepository(config);

        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseContentRoot(Path.GetFullPath(Path.Combine(
                AppContext.BaseDirectory, "..", "..", "..", "..", "..")));
            b.UseEnvironment("Testing");
            b.UseSetting("ConnectionStrings:AuctionDatabase", db.ConnectionString);
        });
    }

    public Task InitializeAsync() => db.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;
    public void Dispose() => factory.Dispose();

    
    [Fact] // R-23
    public async Task Login_WithUsername_Returns200()
    {
        var hash = new PasswordHasher<User>().HashPassword(null!, "AnnaPassword123!");
        await users.Create("anna", "anna@example.test", hash);
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login",
            new { username = "anna", password = "AnnaPassword123!" });

        // Kontrollera
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}