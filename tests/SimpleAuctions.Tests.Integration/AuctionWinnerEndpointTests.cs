using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using MySqlConnector;
using SimpleAuctions.Repositories;
using SimpleAuctions.Tests.Integration;

namespace SimpleAuctions.Tests.Integration;

public class AuctionWinnerEndpointTests
    : IClassFixture<MySqlFixture>, IAsyncLifetime
{
    private readonly MySqlFixture db;
    private readonly IConfiguration configuration;
    private readonly WebApplicationFactory<global::Program> app;

    public AuctionWinnerEndpointTests(MySqlFixture db)
    {
        this.db = db;

        configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:AuctionDatabase"] = db.ConnectionString
            })
            .Build();

        var contentRoot = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

        app = new WebApplicationFactory<global::Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseContentRoot(contentRoot);
                builder.UseEnvironment("Testing");
                builder.UseSetting(
                    "ConnectionStrings:AuctionDatabase",
                    db.ConnectionString);
            });
    }

    public Task InitializeAsync() => db.ResetAsync();

    public Task DisposeAsync()
    {
        app.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task GetAuction_WhenEndedWithBids_ReturnsHighestBidderAsWinner()
    {
        await SetEndTimeAsync(1, DateTime.UtcNow.AddMinutes(-1));

        var bids = new BidRepository(configuration);
        Assert.Null((await bids.Create(1, 10.50m, buyerId: 2)).Error);
        Assert.Null((await bids.Create(1, 11.00m, buyerId: 3)).Error);

        using var client = app.CreateClient();
        using var response = await client.GetAsync("/api/auctions/1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var auction = json.RootElement;
        Assert.True(auction.GetProperty("ended").GetBoolean());
        Assert.Equal(11.00m, auction.GetProperty("currentPrice").GetDecimal());

        var winner = auction.GetProperty("winner");
        Assert.Equal(3, winner.GetProperty("id").GetInt32());
        Assert.Equal("normaluser", winner.GetProperty("username").GetString());
    }

    [Fact]
    public async Task GetAuction_WhenActiveWithBid_DoesNotReturnWinner()
    {
        await SetEndTimeAsync(1, DateTime.UtcNow.AddDays(1));

        var bids = new BidRepository(configuration);
        Assert.Null((await bids.Create(1, 10.00m, buyerId: 2)).Error);

        using var client = app.CreateClient();
        using var response = await client.GetAsync("/api/auctions/1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var auction = json.RootElement;
        Assert.False(auction.GetProperty("ended").GetBoolean());
        Assert.Equal(JsonValueKind.Null, auction.GetProperty("winner").ValueKind);
    }

    [Fact]
    public async Task GetAuction_WhenEndedWithoutBids_ReturnsNoWinner()
    {
        await SetEndTimeAsync(1, DateTime.UtcNow.AddMinutes(-1));

        using var client = app.CreateClient();
        using var response = await client.GetAsync("/api/auctions/1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var auction = json.RootElement;
        Assert.True(auction.GetProperty("ended").GetBoolean());
        Assert.Equal(JsonValueKind.Null, auction.GetProperty("currentPrice").ValueKind);
        Assert.Equal(JsonValueKind.Null, auction.GetProperty("winner").ValueKind);
    }

    [Fact]
    public async Task GetAuction_WhenAuctionDoesNotExist_ReturnsNotFound()
    {
        using var client = app.CreateClient();
        using var response = await client.GetAsync("/api/auctions/999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task SetEndTimeAsync(int auctionId, DateTime endTimeUtc)
    {
        await using var connection = new MySqlConnection(db.ConnectionString);
        await connection.OpenAsync();

        await using var command = new MySqlCommand(
            "UPDATE `Auktioner` SET end_time = @endTime WHERE id = @id;",
            connection);

        command.Parameters.AddWithValue("@endTime", endTimeUtc);
        command.Parameters.AddWithValue("@id", auctionId);

        Assert.Equal(1, await command.ExecuteNonQueryAsync());
    }
}
