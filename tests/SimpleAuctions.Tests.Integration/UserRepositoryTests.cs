using Microsoft.Extensions.Configuration;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.Tests.Integration;

// Testar UserRepository direkt mot en riktig MySQL i Docker (Testcontainers),
// utan att starta API:et. Här kontrolleras att SQL-frågorna gör rätt.
public class UserRepositoryTests : IClassFixture<MySqlFixture>, IAsyncLifetime
{
    private readonly MySqlFixture db;
    private readonly UserRepository users;

    public UserRepositoryTests(MySqlFixture db)
    {
        this.db = db;
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:AuctionDatabase"] = db.ConnectionString
            })
            .Build();
        users = new UserRepository(config);
    }

    // Varje test får ett nytt objekt, så ResetAsync() körs före varje test.
    // Testerna kan alltså inte påverka varandras data.
    public Task InitializeAsync() => db.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact] // R-23: hitta en användare via användarnamnet
    public async Task GetByUsername_ExistingUser_ReturnsUser()
    {
        // Förbered: lösenordet spelar ingen roll här, därför ett påhittat hash
        await users.Create("anna", "anna@example.test", "not-a-real-hash");

        // Gör
        var found = await users.GetByUsername("anna");

        // Kontrollera: rätt användare hittades
        Assert.NotNull(found);
        Assert.Equal("anna@example.test", found.Email);
    }
}
