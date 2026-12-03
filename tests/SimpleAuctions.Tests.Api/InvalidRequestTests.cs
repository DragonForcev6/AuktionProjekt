using System.Net;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;


namespace SimpleAuctions.Tests.Api;

public class InvalidRequestTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient client;
    private readonly WebApplicationFactory<Program> factory;

    public InvalidRequestTests(WebApplicationFactory<Program> factory)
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

    [Fact] // Av-01, TC-10
    public async Task Register_WithMalformedJson_Returns400()
    {
        var body = new StringContent("{\"email\":\"x@example.test\",}",
            Encoding.UTF8, "application/json");

        var response = await client.PostAsync("/api/users", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // AV-06: appen ska vägra starta utan anslutningssträng
    [Fact]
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

}