using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using SimpleAuctions.Repositories;
using SimpleAuctions.Models;

namespace SimpleAuctions.Tests.Integration;

public class AdminAuthorizationTests : IClassFixture<MySqlFixture>, IAsyncLifetime, IDisposable
{
    private readonly MySqlFixture db;
    private readonly AuctionRepository auctions;
    private readonly BidRepository bids;
    private readonly WebApplicationFactory<Program> factory;

    public AdminAuthorizationTests(MySqlFixture db)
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

        factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                var contentRoot = Path.GetFullPath(Path.Combine(
                    AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

                builder.UseContentRoot(contentRoot);
                builder.UseEnvironment("Testing");
                builder.UseSetting("ConnectionStrings:AuctionDatabase", db.ConnectionString);
            });
    }

    public Task InitializeAsync() => db.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => factory.Dispose();

    private async Task<HttpClient> LoginAsync(string email, string password)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { Email = email, Password = password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return client;
    }

    [Fact]
    public async Task AdminEndpoint_WithoutLogin_Returns401()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/admin");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
    [Fact] // AV-04, R-05, TC-18
public async Task SellerBiddingOnOwnAuction_Returns403AndDoesNotSaveBid()
    {
    using var client = await LoginAsync("user@example.test", "UserPassword123!");

    var auctionResponse = await client.PostAsJsonAsync("/api/auctions", new
    {
        name = "Test seller auction",
        endTime = DateTimeOffset.UtcNow.AddDays(1)
    });

    Assert.Equal(HttpStatusCode.Created, auctionResponse.StatusCode);
    var auction = await auctionResponse.Content.ReadFromJsonAsync<Auction>();
    Assert.NotNull(auction);

    var bidResponse = await client.PostAsJsonAsync(
        $"/api/auctions/{auction.Id}/bids",
        new { amount = 100m });

    Assert.Equal(HttpStatusCode.Forbidden, bidResponse.StatusCode);
    Assert.Empty(await bids.GetByAuction(auction.Id));
    }

    [Fact]
    public async Task AdminEndpoint_NormalUser_Returns403()
    {
        using var client = await LoginAsync("user@example.test", "UserPassword123!");

        var response = await client.GetAsync("/api/admin");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AdminEndpoint_AdminUser_Returns200()
    {
        using var client = await LoginAsync("admin@example.test", "AdminPassword123!");

        var response = await client.GetAsync("/api/admin");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task DeleteAuction_WithoutLogin_Returns401()
    {
        using var client = factory.CreateClient();

        var response = await client.DeleteAsync("/api/admin/auctions/1");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.NotNull(await auctions.GetById(1));
    }

    [Fact]
    public async Task DeleteAuction_NormalUser_Returns403()
    {
        using var client = await LoginAsync("user@example.test", "UserPassword123!");

        var response = await client.DeleteAsync("/api/admin/auctions/1");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.NotNull(await auctions.GetById(1));
    }

    [Fact]
    public async Task DeleteAuction_AdminUser_RemovesAuctionAndBids()
    {
        var firstBid = await bids.Create(auctionId: 1, amount: 100m, buyerId: 2);
        var secondBid = await bids.Create(auctionId: 1, amount: 100.50m, buyerId: 2);
        Assert.Null(firstBid.Error);
        Assert.Null(secondBid.Error);

        using var client = await LoginAsync("admin@example.test", "AdminPassword123!");

        var response = await client.DeleteAsync("/api/admin/auctions/1");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Null(await auctions.GetById(1));
        Assert.Empty(await bids.GetByAuction(1));
    }
    [Fact]
    public async Task PlaceBid_WhenAuctionDoesNotExist_Returns404()
    {
    using var client = await LoginAsync(
        "user@example.test",
        "UserPassword123!");

    var response = await client.PostAsJsonAsync(
        "/api/auctions/999/bids",
        new { amount = 10m });

    Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    Assert.Empty(await bids.GetByAuction(999));
    }
}
