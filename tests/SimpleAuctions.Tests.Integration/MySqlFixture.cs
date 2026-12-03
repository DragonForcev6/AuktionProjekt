using MySqlConnector;
using Testcontainers.MySql;

namespace SimpleAuctions.Tests.Integration;

//Startar en MySql - container en gång per 
// testklass och skapar tabellerna med script.sql.
public class MySqlFixture : IAsyncLifetime
{   // Skapar containern
    private readonly MySqlContainer container = new MySqlBuilder("mysql:8.4")
        .WithDatabase("simple_auctions")
        .Build();

    public string ConnectionString => container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await container.StartAsync();
        string script = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "script.sql"));
        await container.ExecScriptAsync(script);
    }

    public Task DisposeAsync() => container.DisposeAsync().AsTask();

    // Känd testdata: töms och läggs in på nytt för varje test.
    public async Task ResetAsync()
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("""
             DELETE FROM bids; DELETE FROM auctions; DELETE FROM users;
            INSERT INTO users (id, email, password_hash) VALUES
                (1, 'seller@example.test', 'not-a-real-hash'),
                (2, 'buyer@example.test',  'not-a-real-hash');
            INSERT INTO auctions (id, name, end_time, seller_id) VALUES
                (1, 'Testauktion', '2030-01-01 12:00:00', 1),
                (2, 'Avslutad auktion', '2020-01-01 12:00:00', 1);
            """, connection);
        await command.ExecuteNonQueryAsync();
    }
}