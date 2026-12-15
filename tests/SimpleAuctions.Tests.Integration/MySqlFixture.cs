using System.Text;
using Microsoft.AspNetCore.Identity;
using MySqlConnector;
using SimpleAuctions.Models;
using Testcontainers.MySql;

namespace SimpleAuctions.Tests.Integration;

//Startar en MySql - container en gång per 
// testklass och skapar tabellerna med script.sql.
public class MySqlFixture : IAsyncLifetime
{   // Skapar containern
    private readonly MySqlContainer container = new MySqlBuilder("mysql:8.4")
        .WithDatabase("auktioner")
        .Build();

    public string ConnectionString => container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await container.StartAsync();
        string script = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "script.sql"));
        var result = await container.ExecScriptAsync(script, Encoding.UTF8);
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"Failed to initialize MySQL schema (exit code {result.ExitCode}).\n{result.Stderr}\n{result.Stdout}");
        }
    }

    public Task DisposeAsync() => container.DisposeAsync().AsTask();

    // Känd testdata: töms och läggs in på nytt för varje test.
    public async Task ResetAsync()
    {
        var hasher = new PasswordHasher<User>();
        var regularUser = new User(3, "user@example.test", "", "normaluser", false);
        var adminUser = new User(4, "admin@example.test", "", "adminuser", true);
        var regularPasswordHash = hasher.HashPassword(regularUser, "UserPassword123!");
        var adminPasswordHash = hasher.HashPassword(adminUser, "AdminPassword123!");

        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("""
            DELETE FROM `Bud`;
            DELETE FROM `Auktioner`;
            DELETE FROM `Användare`;

            INSERT INTO `Användare` (id, email, password_hash, username, is_admin) VALUES
                (1, 'seller@example.test', 'not-a-real-hash', 'seller', FALSE),
                (2, 'buyer@example.test', 'not-a-real-hash', 'buyer', FALSE),
                (3, 'user@example.test', @regularPasswordHash, 'normaluser', FALSE),
                (4, 'admin@example.test', @adminPasswordHash, 'adminuser', TRUE);

            INSERT INTO `Auktioner` (id, name, end_time, seller_id) VALUES
                (1, 'Testauktion', '2030-01-01 12:00:00', 1);
            """, connection);
        command.Parameters.AddWithValue("@regularPasswordHash", regularPasswordHash);
        command.Parameters.AddWithValue("@adminPasswordHash", adminPasswordHash);
        await command.ExecuteNonQueryAsync();
    }
}
