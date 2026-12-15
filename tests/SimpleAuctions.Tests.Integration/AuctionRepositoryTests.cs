using Microsoft.Extensions.Configuration;
using MySqlConnector;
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
    public async Task Create_WithStartPriceAndDescription_IsSavedAndReadBack()
    {
        var created = await auctions.Create("Gjutjärnsgryta 4 l", DateTimeOffset.UtcNow.AddDays(7),
            sellerId: 1, startPrice: 100.50m, description: "Emaljerad, knappt använd.");

        var saved = await auctions.GetById(created.Id);

        Assert.NotNull(saved);
        Assert.Equal(100.50m, saved.StartPrice);
        Assert.Equal("Emaljerad, knappt använd.", saved.Description);
    }

    [Fact]
    public async Task Create_WithoutStartPrice_DefaultsToZero()
    {
        var created = await auctions.Create("Kavel i bok", DateTimeOffset.UtcNow.AddDays(7), sellerId: 1);

        var saved = await auctions.GetById(created.Id);

        Assert.NotNull(saved);
        Assert.Equal(0m, saved.StartPrice);
        Assert.Null(saved.Description);
    }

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

    [Fact]
    public async Task GetAll_ExcludesEndedAuctionsByDefault()
    {
        var now = new DateTimeOffset(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

        var ended = await auctions.Create("Ended auction", now.AddMinutes(-1), sellerId: 1);
        var active = await auctions.Create("Active auction", now.AddMinutes(1), sellerId: 1);

        var result = await auctions.GetAll(
            includeEnded: false,
            sortBy: "ending",
            sortOrder: "asc",
            now);

        Assert.Contains(result, auction => auction.Id == active.Id);
        Assert.DoesNotContain(result, auction => auction.Id == ended.Id);
    }

    [Fact]
    public async Task GetAll_IncludeEndedTrue_ReturnsEndedAndActiveAuctions()
    {
        var now = new DateTimeOffset(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

        var ended = await auctions.Create("Ended auction", now.AddMinutes(-1), sellerId: 1);
        var active = await auctions.Create("Active auction", now.AddMinutes(1), sellerId: 1);

        var result = await auctions.GetAll(
            includeEnded: true,
            sortBy: "ending",
            sortOrder: "asc",
            now);

        Assert.Contains(result, auction => auction.Id == ended.Id);
        Assert.Contains(result, auction => auction.Id == active.Id);
    }

    [Fact]
    public async Task GetAll_AuctionEndingExactlyNow_IsStillActive()
    {
        var now = new DateTimeOffset(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

        var auction = await auctions.Create("Ends now", now, sellerId: 1);

        var result = await auctions.GetAll(
            includeEnded: false,
            sortBy: "ending",
            sortOrder: "asc",
            now);

        Assert.Contains(result, item => item.Id == auction.Id);
    }

    [Fact]
    public async Task GetAll_SortsAllFieldsAscendingAndDescending()
    {
        var now = new DateTimeOffset(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

        // Remove the fixture auction so it cannot affect expected ordering.
        Assert.True(await auctions.DeleteWithBids(1));

        var zebra = await auctions.Create("Zebra", now.AddDays(1), sellerId: 1);
        var apple = await auctions.Create("Apple", now.AddDays(1), sellerId: 3);
        var mango = await auctions.Create("Mango", now.AddDays(1), sellerId: 1);
        var banana = await auctions.Create("Banana", now.AddDays(1), sellerId: 3);

        await SetStartPriceAsync(mango.Id, 25m);
        // Banana keeps the default start price of 0.

        Assert.Null((await bids.Create(zebra.Id, 100m, buyerId: 2)).Error);
        Assert.Null((await bids.Create(apple.Id, 10m, buyerId: 2)).Error);
        Assert.Null((await bids.Create(apple.Id, 10.50m, buyerId: 2)).Error);
        // Mango and Banana have no bids.

        async Task<int[]> OrderedIds(string sortBy, string sortOrder)
        {
            var result = await auctions.GetAll(includeEnded: true, sortBy, sortOrder, now);
            return result.Select(item => item.Id).ToArray();
        }

        Assert.Equal(new[] { apple.Id, banana.Id, mango.Id, zebra.Id }, await OrderedIds("name", "asc"));
        Assert.Equal(new[] { zebra.Id, mango.Id, banana.Id, apple.Id }, await OrderedIds("name", "desc"));

        Assert.Equal(new[] { banana.Id, apple.Id, mango.Id, zebra.Id }, await OrderedIds("currentbid", "asc"));
        Assert.Equal(new[] { zebra.Id, mango.Id, apple.Id, banana.Id }, await OrderedIds("currentbid", "desc"));

        Assert.Equal(new[] { mango.Id, banana.Id, zebra.Id, apple.Id }, await OrderedIds("bidcount", "asc"));
        Assert.Equal(new[] { apple.Id, zebra.Id, mango.Id, banana.Id }, await OrderedIds("bidcount", "desc"));

        // Fixture usernames: sellerId 3 is "normaluser"; sellerId 1 is "seller".
        // Auctions with matching usernames tie-break by auction ID ascending.
        Assert.Equal(new[] { apple.Id, banana.Id, zebra.Id, mango.Id }, await OrderedIds("seller", "asc"));
        Assert.Equal(new[] { zebra.Id, mango.Id, apple.Id, banana.Id }, await OrderedIds("seller", "desc"));
    }

    private async Task SetStartPriceAsync(int auctionId, decimal price)
    {
        await using var connection = new MySqlConnection(db.ConnectionString);
        await connection.OpenAsync();

        await using var command = new MySqlCommand(
            "UPDATE `Auktioner` SET start_price = @price WHERE id = @id;",
            connection);

        command.Parameters.AddWithValue("@price", price);
        command.Parameters.AddWithValue("@id", auctionId);

        Assert.Equal(1, await command.ExecuteNonQueryAsync());
    }
}