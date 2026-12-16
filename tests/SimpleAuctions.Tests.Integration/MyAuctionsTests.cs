using Microsoft.Extensions.Configuration;
using SimpleAuctions.Repositories;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using SimpleAuctions.Models;

namespace SimpleAuctions.Tests.Integration;

// R-34: en inloggad användare ser sina egna auktioner och auktioner hen har budat på.
// Testar AuctionRepository och API:et mot en riktig MySQL i Docker (Testcontainers).

public class MyAuctionsTests : IClassFixture<MySqlFixture>, IAsyncLifetime, IDisposable
{
    private readonly MySqlFixture db;
    private readonly AuctionRepository auctions;
    private readonly BidRepository bids;
    private readonly WebApplicationFactory<Program> factory;

    public MyAuctionsTests(MySqlFixture db)
    {
        this.db = db;
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            { ["ConnectionStrings:AuctionDatabase"] = db.ConnectionString })
            .Build();
        auctions = new AuctionRepository(config);
        bids = new BidRepository(config);

        // Appen startas mot testdatabasen, så vi kan anropa API:et som inloggad.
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

    [Fact] // R-34
    public async Task GetBySeller_ReturnsOnlyThatSellerAuctions()
    {
        await auctions.Create("Kastrull", DateTimeOffset.UtcNow.AddDays(1), 3);
        await auctions.Create("Stekpanna", DateTimeOffset.UtcNow.AddDays(-1), 3);

        var mine = await auctions.GetBySeller(3);

        Assert.Equal(2, mine.Count);
        Assert.All(mine, a => Assert.Equal(3, a.SellerId));

    }

    [Fact] // R-34
    public async Task GetBidOnBy_ReturnsEachAuctionOnce()
    {
        var kastrull = await auctions.Create("Kastrull", DateTimeOffset.UtcNow.AddDays(1), 1);
        var stekpanna = await auctions.Create("Stekpanna", DateTimeOffset.UtcNow.AddDays(1), 1);

        // Kontrollera att varje bud verkligen sparas, annars testar vi inte det vi tror.
        Assert.Null((await bids.Create(kastrull.Id, 100, 3)).Error);
        Assert.Null((await bids.Create(kastrull.Id, 200, 3)).Error);
        Assert.Null((await bids.Create(stekpanna.Id, 100, 4)).Error);
        Assert.Null((await bids.Create(stekpanna.Id, 200, 4)).Error);

        var bidOn = await auctions.GetBidOnBy(3);
        var only = Assert.Single(bidOn);

        Assert.Equal(kastrull.Id, only.Id);
    }

    [Fact] // R-34: hela kedjan, inloggad användare anropar API:et
    public async Task GetBidded_LoggedIn_ReturnsAuctionsIBidOn()
    {
        var kastrull = await auctions.Create("Kastrull", DateTimeOffset.UtcNow.AddDays(1), 1);
        await bids.Create(kastrull.Id, 100, 3);

        // Kakan för inloggning är Secure, så klienten måste använda https.
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
        var login = await client.PostAsJsonAsync("/api/auth/login",
            new { username = "normaluser", password = "UserPassword123!" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var response = await client.GetAsync("/api/auctions/bidded");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var list = await response.Content.ReadFromJsonAsync<List<Auction>>();
        var only = Assert.Single(list!);
        Assert.Equal(kastrull.Id, only.Id);
    }
}