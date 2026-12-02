using System.Net;
using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SimpleAuctions.Tests.Api;

public class InvalidRequestTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient client;

    public InvalidRequestTests(WebApplicationFactory<Program> factory)
    {
        // Påhittad anslutningssträng: testet ska inte behöva någon databas,
        // eftersom felet uppstår innan databasen används.
        client = factory.WithWebHostBuilder(b =>
            b.UseSetting("ConnectionStrings: AuctionDatabase", "Server=none;"))
            .CreateClient();
    }

    [Fact] // Av-01, TC-10
    public async Task Register_WithMalformedJson_Returns400()
    {
        var body = new StringContent("{\"email\":\"x@example.test\",}",
            Encoding.UTF8, "application/json");

        var response = await client.PostAsync("/api/users", body);
        
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

}