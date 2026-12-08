using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SimpleAuctions.Tests.Api;

public class UserProfileTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> app;

    public UserProfileTests(WebApplicationFactory<Program> factory)
    {
        app = factory.WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Testing");
            b.UseSetting("ConnectionStrings:AuctionDatabase", "Server=none;");
        });
    }

    [Fact]
    public async Task GetUser_NotLoggedIn_Returns401()
    {
        // Förbered: en klient utan inloggning
        var client = app.CreateClient();
        
        // Gör: hämta en profil
        var response = await client.GetAsync("/api/users/1");
        
        // Kontrollera
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}