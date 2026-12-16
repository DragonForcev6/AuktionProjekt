using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SimpleAuctions.Tests.Api;

public class MyAuctionsEndpointTests : IClassFixture<ApiWebApplicationFactory>
{
    private readonly WebApplicationFactory<global::Program> app;

    public MyAuctionsEndpointTests(ApiWebApplicationFactory factory)
    {
        app = factory.WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Testing");
            b.UseSetting("ConnectionStrings:AuctionDatabase", "Server=none;");
        });
    }

    [Theory] // R-34
    [InlineData("/api/auctions/mine")]
    [InlineData("/api/auctions/bidded")]
    public async Task Get_NotLoggedIn_Returns401(string url)
    {
        var client = app.CreateClient();
        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}