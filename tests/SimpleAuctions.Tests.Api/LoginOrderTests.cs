using System.Net;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SimpleAuctions.Tests.Api;

public class LoginOrderTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient client;

    public LoginOrderTests(WebApplicationFactory<Program> factory)
    {
        // Ingen databas behövs: svaret ska komma innan databasen används.
        client = factory.WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Testing");
            b.UseSetting("ConnectionStrings:AuctionDatabase", "Server=none;");
        }).CreateClient();
    }

    [Theory] // AV-07, TC-13, TC-14: inloggning ska kontrolleras före bodyn
    [InlineData("/api/auctions", "{\"name\":\"Kockkniv 20 cm\",\"endTime\":\"imorgon\"}")]
    [InlineData("/api/auctions", "{\"name\":\"Kockkniv 20 cm\",}")]
    [InlineData("/api/auctions/1/bids", "{\"amount\":\"inte ett tal\"}")]
    public async Task Post_NotLoggedIn_WithInvalidBody_Returns401(string url, string json)
    {
        var body = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await client.PostAsync(url, body);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
   
}
public partial class Program { }