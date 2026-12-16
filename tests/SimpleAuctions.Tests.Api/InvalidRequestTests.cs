using System.Net;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net.Http.Json;

namespace SimpleAuctions.Tests.Api;

public class InvalidRequestTests : IClassFixture<ApiWebApplicationFactory>
{
    private readonly HttpClient client;
    private readonly WebApplicationFactory<global::Program> factory;

    public InvalidRequestTests(ApiWebApplicationFactory factory)
    {
        this.factory = factory;

        // Påhittad anslutningssträng: testet ska inte behöva någon databas,
        // eftersom felet uppstår innan databasen används.
        // "Testing": inga user-secrets, så testet beter sig som i CI.
        client = factory.WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Testing");
            b.UseSetting("ConnectionStrings:AuctionDatabase", "Server=none;");
        }).CreateClient();
    }

    [Fact] // AV-01, TC-10
    public async Task Register_WithMalformedJson_Returns400()
    {
        var body = new StringContent("{\"email\":\"x@example.test\",}",
            Encoding.UTF8, "application/json");

        var response = await client.PostAsync("/api/users", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact] // AV-06, TC-21: appen ska vägra starta utan anslutningssträng
    public void App_WithoutConnectionString_FailsAtStartup()
    {
        var app = factory.WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Testing");
            b.UseSetting("ConnectionStrings:AuctionDatabase", ""); // tom = saknas
        });

        var ex = Assert.ThrowsAny<Exception>(() => app.CreateClient());
        Assert.Contains("ConnectionStrings:AuctionDatabase", ex.ToString());
    }

    [Fact] // R-23: man loggar in med e-post ELLER användarnamn, inte båda
    public async Task Login_WithBothEmailAndUsername_Returns400()
    {
        // Gör: skicka både e-post och användarnamn
        var response = await client.PostAsJsonAsync("/api/auth/login",
            new { username = "anna", email = "anna@example.test", password = "DemoPassword123!" });

        // Kontrollera: 400 redan innan databasen används (därför räcker låtsasdatabasen)
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
