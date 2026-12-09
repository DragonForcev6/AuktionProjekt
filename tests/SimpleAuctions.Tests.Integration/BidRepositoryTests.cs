using Microsoft.Extensions.Configuration;
using SimpleAuctions.Repositories;
using SimpleAuctions.Rules;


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
                ["ConnectionStrings:AuktionerDatabase"] = db.ConnectionString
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

}


