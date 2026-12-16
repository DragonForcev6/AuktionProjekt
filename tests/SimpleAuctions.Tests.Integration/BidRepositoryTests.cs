using Microsoft.Extensions.Configuration;
using SimpleAuctions.Repositories;
using SimpleAuctions.Rules;
using MySqlConnector;


namespace SimpleAuctions.Tests.Integration;

public class BidRepositoryTests : IClassFixture<MySqlFixture>, IAsyncLifetime
{
    private readonly MySqlFixture db;
    private readonly BidRepository bids;

    public BidRepositoryTests(MySqlFixture db)
    {
        this.db = db;
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:AuctionDatabase"] = db.ConnectionString
            })
        .Build();
        bids = new BidRepository(config);
    }
    // Varje test får ett nytt objekt, så ResetAsync() körs före varje test. 
    // Testerna kan alltså inte påverka varandras data.
    public Task InitializeAsync() => db.ResetAsync(); 
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact] // TC-23: gränsen i BidRules måste rymmas i DECIMAL(12,2)
    public async Task Create_BidAtMaxAmount_IsSavedAndReadBackUnchanged()
    {
        var result = await bids.Create(auctionId: 1, BidRules.MaxAmount, buyerId: 2);

        Assert.Null(result.Error);
        var saved = Assert.Single(await bids.GetByAuction(1));
        Assert.Equal(BidRules.MaxAmount, saved.Amount);
    }

    [Fact] // AV-05, R-06: ett bud måste vara minst 0,50 kr över högsta budet
    public async Task Create_BidBelowHighestBidPlusIncrement_IsRejected()
    {
        await bids.Create(auctionId: 1, 100m, buyerId: 2);

        var result = await bids.Create(auctionId: 1, 100.49m, buyerId: 2);

        Assert.Equal("Amount must be at least 100.50.", result.Error);
        Assert.Single(await bids.GetByAuction(1)); // bara det första budet sparades
    }

    [Fact] // AV-05, R-06: precis på gränsen
    public async Task Create_BidAtHighestBidPlusIncrement_IsSaved()
    {
        await bids.Create(auctionId: 1, 100m, buyerId: 2);

        var result = await bids.Create(auctionId: 1, 100.50m, buyerId: 2);

        Assert.Null(result.Error);
        Assert.Equal(2, (await bids.GetByAuction(1)).Count);
    }

        [Fact] // R-04, R-06: första budet måste vara minst startpriset + 0,50
    public async Task Create_FirstBidBelowStartPricePlusIncrement_IsRejected()
    {
        await SetStartPrice(auctionId: 1, 100m);

        var result = await bids.Create(auctionId: 1, 100.49m, buyerId: 2);

        Assert.Equal("Amount must be at least 100.50.", result.Error);
        Assert.Empty(await bids.GetByAuction(1)); // inget bud sparades
    }

    [Fact] // R-04, R-06: precis på gränsen
    public async Task Create_FirstBidAtStartPricePlusIncrement_IsSaved()
    {
        await SetStartPrice(auctionId: 1, 100m);

        var result = await bids.Create(auctionId: 1, 100.50m, buyerId: 2);

        Assert.Null(result.Error);
        Assert.Single(await bids.GetByAuction(1));
    }

    // Ger testauktionen ett startpris direkt i databasen
    private async Task SetStartPrice(int auctionId, decimal startPrice)
    {
        await using var connection = new MySqlConnection(db.ConnectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "UPDATE `Auktioner` SET start_price = @price WHERE id = @id;", connection);
        command.Parameters.AddWithValue("@price", startPrice);
        command.Parameters.AddWithValue("@id", auctionId);
        await command.ExecuteNonQueryAsync();
    }

}


