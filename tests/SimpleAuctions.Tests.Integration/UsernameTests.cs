using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.Tests.Integration;

// R-23 och R-25: användarnamn vid inloggning och registrering.
// Testerna går mot HELA API:et (WebApplicationFactory startar appen i minnet)
// och en riktig MySQL som Testcontainers startar i Docker. Docker måste alltså
// vara igång. Så testas allt på riktigt: endpoint, lösenordskontroll, spärr och SQL.
public class UsernameTests : IClassFixture<MySqlFixture>, IAsyncLifetime, IDisposable
{
    private const string AnnasPassword = "AnnaPassword123!";

    private readonly MySqlFixture db;
    private readonly UserRepository users;
    private readonly WebApplicationFactory<Program> factory;

    public UsernameTests(MySqlFixture db)
    {
        this.db = db;

        // Repositoryt används för att lägga in testdata direkt i databasen.
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            { ["ConnectionStrings:AuctionDatabase"] = db.ConnectionString })
            .Build();
        users = new UserRepository(config);

        // Appen startas mot testdatabasen. Varje test får en ny app,
        // så spärrens räknare börjar alltid från noll.
        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseContentRoot(Path.GetFullPath(Path.Combine(
                AppContext.BaseDirectory, "..", "..", "..", "..", "..")));
            b.UseEnvironment("Testing");
            b.UseSetting("ConnectionStrings:AuctionDatabase", db.ConnectionString);
        });
    }

    // Databasen töms och fylls med känd testdata före varje test.
    public Task InitializeAsync() => db.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;
    public void Dispose() => factory.Dispose();

    // Anna finns inte i den vanliga testdatan, och hon behöver ett RIKTIGT
    // lösenordshash för att inloggningen ska kunna lyckas.
    private async Task CreateAnnaAsync()
    {
        var hash = new PasswordHasher<User>().HashPassword(null!, AnnasPassword);
        await users.Create("anna", "anna@example.test", hash);
    }

    [Fact] // R-23
    public async Task Login_WithUsername_Returns200()
    {
        // Förbered
        await CreateAnnaAsync();
        var client = factory.CreateClient();

        // Gör: logga in med bara användarnamn, ingen e-post
        var response = await client.PostAsJsonAsync("/api/auth/login",
            new { username = "anna", password = AnnasPassword });

        // Kontrollera
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact] // R-23 + R-22: en admin är admin oavsett hur hen loggar in
    public async Task Login_AdminWithUsername_ResponseSaysIsAdmin()
    {
        // Förbered: adminuser finns redan i testdatan (MySqlFixture), med riktigt lösenord
        var client = factory.CreateClient();

        // Gör: logga in med användarnamn i stället för e-post
        var response = await client.PostAsJsonAsync("/api/auth/login",
            new { username = "adminuser", password = "AdminPassword123!" });

        // Kontrollera: samma svar som vid inloggning med e-post, isAdmin = true
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("user").GetProperty("isAdmin").GetBoolean());
    }

    [Fact] // R-25
    public async Task Login_FailuresWithEmailAndUsername_CountTogether_Returns429()
    {
        // Förbered
        await CreateAnnaAsync();
        var client = factory.CreateClient();

        // Gör: 3 fel med e-post + 2 fel med användarnamn = 5 fel på SAMMA konto
        for (int i = 0; i < 3; i++)
        {
            await client.PostAsJsonAsync("/api/auth/login",
                new { email = "anna@example.test", password = "WrongPassword!" });
        }
        for (int i = 0; i < 2; i++)
        {
            await client.PostAsJsonAsync("/api/auth/login",
                new { username = "anna", password = "WrongPassword!" });
        }

        // Sjätte försöket har RÄTT lösenord
        var response = await client.PostAsJsonAsync("/api/auth/login",
            new { username = "anna", password = AnnasPassword });

        // Kontrollera: ändå 429, eftersom kontot redan är spärrat.
        // Räknades e-post och användarnamn var för sig hade Anna kommit in (200).
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    [Fact] // R-23
    public async Task Register_WithTakenUsername_Returns409()
    {
        // Förbered
        await CreateAnnaAsync();
        var client = factory.CreateClient();

        // Gör: registrera samma användarnamn men en ANNAN e-post,
        // så att det bara är användarnamnet som krockar
        var response = await client.PostAsJsonAsync("/api/users",
            new { username = "anna", email = "other@example.test", password = AnnasPassword });

        // Kontrollera
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}
