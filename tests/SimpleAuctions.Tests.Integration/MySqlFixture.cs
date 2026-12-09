using MySqlConnector;
using Testcontainers.MySql;
using Microsoft.AspNetCore.Identity;
using SimpleAuctions.Models;
namespace SimpleAuctions.Tests.Integration;

//Startar en MySql - container en gång per 
// testklass och skapar tabellerna med Database.sql och Insert_Data.sql
public class MySqlFixture : IAsyncLifetime
{   // Skapar containern
    private readonly MySqlContainer container = new MySqlBuilder("mysql:8.4")
        .WithDatabase("auktioner")
        .Build();

    public string ConnectionString => container.GetConnectionString();

    public async Task InitializeAsync()
{
    await container.StartAsync();

    string databaseScript = await File.ReadAllTextAsync(
        Path.Combine(AppContext.BaseDirectory, "Database.sql"));

    string insertScript = await File.ReadAllTextAsync(
        Path.Combine(AppContext.BaseDirectory, "Insert_Data.sql"));

    await using var connection =
        new MySqlConnection(ConnectionString);

    await connection.OpenAsync();

    foreach (var statement in databaseScript.Split(';'))
    {
        if (string.IsNullOrWhiteSpace(statement))
            continue;

        await using var command =
            new MySqlCommand(statement, connection);

        await command.ExecuteNonQueryAsync();
    }

    foreach (var statement in insertScript.Split(';'))
    {
        if (string.IsNullOrWhiteSpace(statement))
            continue;

        await using var command =
            new MySqlCommand(statement, connection);

        await command.ExecuteNonQueryAsync();
    }
}

    public Task DisposeAsync() => container.DisposeAsync().AsTask();

    // Känd testdata: töms och läggs in på nytt för varje test.
public async Task ResetAsync()
{
    // Create valid password hashes for the two test accounts.
    var hasher = new PasswordHasher<User>();

    var normalUser = new User(
        3, "user@example.test", "", "normaluser", false);

    var adminUser = new User(
        4, "admin@example.test", "", "adminuser", true);

    string normalHash = hasher.HashPassword(
        normalUser, "UserPassword123!");

    string adminHash = hasher.HashPassword(
        adminUser, "AdminPassword123!");

    await using var connection =
        new MySqlConnection(ConnectionString);

    await connection.OpenAsync();

    await using var command = new MySqlCommand("""
        DELETE FROM `Bud`;
        DELETE FROM `Auktioner`;
        DELETE FROM `Användare`;

        INSERT INTO `Användare`
            (id, email, password_hash, username, is_admin)
        VALUES
            (1, 'seller@example.test', 'not-a-real-hash', 'seller', FALSE),
            (2, 'buyer@example.test', 'not-a-real-hash', 'buyer', FALSE),
            (3, 'user@example.test', @normalHash, 'normaluser', FALSE),
            (4, 'admin@example.test', @adminHash, 'adminuser', TRUE);

        INSERT INTO `Auktioner`
            (id, name, end_time, seller_id)
        VALUES
            (1, 'Testauktion', '2030-01-01 12:00:00', 1);
        """, connection);

    command.Parameters.AddWithValue("@normalHash", normalHash);
    command.Parameters.AddWithValue("@adminHash", adminHash);

    await command.ExecuteNonQueryAsync();
}
}