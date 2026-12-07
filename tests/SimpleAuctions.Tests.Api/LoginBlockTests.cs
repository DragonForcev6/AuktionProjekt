using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using SimpleAuctions.Services;

namespace SimpleAuctions.Tests.Api;

// AV-14: ett spärrat konto ska få 429 Too Many Requests.
// Ingen databas behövs: spärren kontrolleras innan databasen används.
public class LoginBlockTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> app;

    public LoginBlockTests(WebApplicationFactory<Program> factory)
    {
        app = factory.WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Testing");
            b.UseSetting("ConnectionStrings:AuctionDatabase", "Server=none;");
        });
    }

    [Fact]
    public async Task Login_AfterFiveFailures_Returns429()
    {
        // Förbered: kontot har redan 5 misslyckade försök
        var client = app.CreateClient();
        var tracker = app.Services.GetRequiredService<LoginAttemptTracker>();
        for (int i = 0; i < LoginAttemptTracker.MaxFailures; i++)
        {
            tracker.RegisterFailure("blocked@example.test");
        }

        // Gör: försök logga in igen (stora bokstäver och mellanslag ska inte kringgå spärren)
        var response = await client.PostAsJsonAsync("/api/auth/login",
            new { email = " Blocked@Example.test ", password = "DemoPassword123!" });

        // Kontrollera
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }
}
