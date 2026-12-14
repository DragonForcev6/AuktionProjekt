using Microsoft.Extensions.Configuration;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.Tests.Integration;

public class AuctionRepositoryTests : IClassFixture<MySqlFixture>, IAsyncLifetime
{
    private readonly MySqlFixture db;
    private readonly AuctionRepository auctions;
    private readonly BidRepository bids;

    public AuctionRepositoryTests(MySqlFixture db)
    {
        this.db = db;

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:AuctionDatabase"] = db.ConnectionString
            })
            .Build();

        auctions = new AuctionRepository(config);
        bids = new BidRepository(config);
    }

    public Task InitializeAsync() => db.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task DeleteWithBids_RemovesTargetAuctionAndBids_LeavesOtherAuctionAndBids()
    {
        await bids.Create(auctionId: 1, amount: 100m, buyerId: 2);
        await bids.Create(auctionId: 1, amount: 100.50m, buyerId: 2);

        var otherAuction = await auctions.Create(
            "Unrelated test auction",
            DateTimeOffset.UtcNow.AddDays(1),
            sellerId: 1);

        await bids.Create(otherAuction.Id, amount: 50m, buyerId: 2);

        var deleted = await auctions.DeleteWithBids(1);

        Assert.True(deleted);
        Assert.Null(await auctions.GetById(1));
        Assert.Empty(await bids.GetByAuction(1));

        Assert.NotNull(await auctions.GetById(otherAuction.Id));
        Assert.Single(await bids.GetByAuction(otherAuction.Id));
    }

    [Fact]
    public async Task DeleteWithBids_UnknownAuction_ReturnsFalseAndLeavesSeedAuction()
    {
        var deleted = await auctions.DeleteWithBids(999);

        Assert.False(deleted);
        Assert.NotNull(await auctions.GetById(1));
    }
}
