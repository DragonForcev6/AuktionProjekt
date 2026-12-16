using Microsoft.Extensions.Configuration;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.Tests.Integration;

// R-34: en inloggad användare ser sina egna auktioner och auktioner hen har budat på.
// Testar AuctionRepository direkt mot en riktig MySQL i Docker (Testcontainers).

public class MyAuctionsTests : IClassFixture<MySqlFixture>, IAsyncLifetime
{
    private readonly MySqlFixture db;
    private readonly AuctionRepository auctions;
    private readonly BidRepository bids;

    public MyAuctionsTests(MySqlFixture db)
    {
        this.db = db;
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            { ["ConnectionStrings:AuctionDatabase"] = db.ConnectionString })
            .Build();
        auctions = new AuctionRepository(config);
        bids = new BidRepository(config);
    }

    // Databasen töms och fylls med känd testdata före varje test.
    public Task InitializeAsync() => db.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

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
        await bids.Create(kastrull.Id, 100, 3);
        await bids.Create(kastrull.Id, 200, 3);
        await bids.Create(stekpanna.Id, 100, 4);
        await bids.Create(stekpanna.Id, 200, 4);

        var bidOn = await auctions.GetBidOnBy(3);

        var only = Assert.Single(bidOn);

        Assert.Equal(kastrull.Id, only.Id);
    }
}