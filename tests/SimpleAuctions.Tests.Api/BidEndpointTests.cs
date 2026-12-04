using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MySqlConnector;
using SimpleAuctions.Models;
using Testcontainers.MySql;
using System.Net;
using System.Net.Http.Json;
namespace SimpleAuctions.Tests.Api;

public class BidEndpointTests : IAsyncLifetime
{
    private readonly MySqlContainer database = new MySqlBuilder("mysql:8.4")
        .WithDatabase("simple_auctions")
        .Build();

    private WebApplicationFactory<Program> factory = null!;
    private HttpClient client = null!;

    public async Task InitializeAsync()
    {
        await database.StartAsync();
        await database.ExecScriptAsync("""
        CREATE TABLE users (
            id INT AUTO_INCREMENT PRIMARY KEY,
            username VARCHAR(50) NULL UNIQUE,
            email VARCHAR(254) NOT NULL UNIQUE,
            password_hash VARCHAR(512) NOT NULL
        ) ENGINE=InnoDB;

        CREATE TABLE auctions (
            id INT AUTO_INCREMENT PRIMARY KEY,
            name VARCHAR(200) NOT NULL,
            end_time DATETIME(6) NOT NULL,
            seller_id INT NOT NULL,
            FOREIGN KEY (seller_id) REFERENCES users(id)
        ) ENGINE=InnoDB;

        CREATE TABLE bids (
            id INT AUTO_INCREMENT PRIMARY KEY,
            amount DECIMAL(12,2) NOT NULL,
            time DATETIME(6) NOT NULL,
            buyer_id INT NOT NULL,
            auction_id INT NOT NULL,
            FOREIGN KEY (buyer_id) REFERENCES users(id),
            FOREIGN KEY (auction_id) REFERENCES auctions(id),
            INDEX auction_amount (auction_id, amount)
        ) ENGINE=InnoDB;
        """);

        factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
                builder.UseSetting(
                    "ConnectionStrings:AuctionDatabase",
                    database.GetConnectionString()));

        client = factory.CreateClient();
    }


public async Task DisposeAsync()
{
    client?.Dispose();

    if (factory is not null)
        await factory.DisposeAsync();

    await database.DisposeAsync();
}

private async Task SeedExpiredAuctionAsync()
{
    
    await using var connection =
        new MySqlConnection(database.GetConnectionString());

    await connection.OpenAsync();

    var hasher = new PasswordHasher<User>();
    var buyer = new User(2, "buyer@example.test", "");
    var passwordHash = hasher.HashPassword(buyer, "TestPassword123!");

    await using var command = new MySqlCommand("""
        INSERT INTO users (id, email, password_hash) VALUES
            (1, 'seller@example.test', 'not-a-real-hash'),
            (2, 'buyer@example.test', @passwordHash);

        INSERT INTO auctions (id, name, end_time, seller_id)
        VALUES (1, 'Expired test auction', '2020-01-01 12:00:00', 1);
        """, connection);

    command.Parameters.AddWithValue("@passwordHash", passwordHash);

    await command.ExecuteNonQueryAsync();
}
// AV-12 automated test.
[Fact]
public async Task PlaceBid_OnExpiredAuction_Returns409Conflict()
{
    await SeedExpiredAuctionAsync();

    var loginResponse = await client.PostAsJsonAsync(
        "/api/auth/login",
        new
        {
            email = "buyer@example.test",
            password = "TestPassword123!"
        });

    Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

    var bidResponse = await client.PostAsJsonAsync(
        "/api/auctions/1/bids",
        new { amount = 100 });

    Assert.Equal(HttpStatusCode.Conflict, bidResponse.StatusCode);

    var responseBody = await bidResponse.Content.ReadAsStringAsync();

    Assert.Contains("The auction has ended.", responseBody);

    await using var connection =
        new MySqlConnection(database.GetConnectionString());

    await connection.OpenAsync();

    await using var command = new MySqlCommand(
        "SELECT COUNT(*) FROM bids WHERE auction_id = 1;",
        connection);

    var bidCount = Convert.ToInt32(await command.ExecuteScalarAsync());

    Assert.Equal(0, bidCount);
}
}