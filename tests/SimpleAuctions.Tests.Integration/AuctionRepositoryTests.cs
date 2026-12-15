using Microsoft.Extensions.Configuration;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.Tests.Integration;

public class AuctionRepositoryTests : IClassFixture<MySqlFixture>, IAsyncLifetime
{
    private readonly MySqlFixture db;
    private readonly AuctionRepository auctions;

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
    }

    // Känd testdata före varje test
    public Task InitializeAsync() => db.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact] // R-04: startpris och beskrivning sparas och läses tillbaka oförändrade
    public async Task Create_WithStartPriceAndDescription_IsSavedAndReadBack()
    {
        var created = await auctions.Create("Gjutjärnsgryta 4 l", DateTimeOffset.UtcNow.AddDays(7),
            sellerId: 1, startPrice: 100.50m, description: "Emaljerad, knappt använd.");

        var saved = await auctions.GetById(created.Id);

        Assert.NotNull(saved);
        Assert.Equal(100.50m, saved.StartPrice);
        Assert.Equal("Emaljerad, knappt använd.", saved.Description);
    }

    [Fact] // R-04: utan startpris blir det 0, och beskrivningen är valfri
    public async Task Create_WithoutStartPrice_DefaultsToZero()
    {
        var created = await auctions.Create("Kavel i bok", DateTimeOffset.UtcNow.AddDays(7), sellerId: 1);

        var saved = await auctions.GetById(created.Id);

        Assert.NotNull(saved);
        Assert.Equal(0m, saved.StartPrice);
        Assert.Null(saved.Description);
    }
}