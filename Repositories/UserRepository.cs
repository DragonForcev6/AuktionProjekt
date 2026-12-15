using MySqlConnector;
using SimpleAuctions.Models;

namespace SimpleAuctions.Repositories;

public class UserRepository(IConfiguration configuration)
{
    private readonly string connectionString = configuration.GetConnectionString("AuctionDatabase")
        ?? throw new InvalidOperationException("Missing ConnectionStrings:AuctionDatabase.");

    public async Task<User?> GetByEmail(string email)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT id, email, password_hash, username, is_admin FROM `Användare` WHERE email = @email;", connection);
        command.Parameters.AddWithValue("@email", email);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync()
            ? new User(
                reader.GetInt32("id"),
                reader.GetString("email"),
                reader.GetString("password_hash"),
                reader.IsDBNull(reader.GetOrdinal("username")) ? null : reader.GetString("username"),
                reader.GetBoolean("is_admin"))
            : null;
    }

    public async Task<User?> GetByUsername(string username)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT id, email, password_hash, username, is_admin FROM `Användare` WHERE username = @username;", connection);
        command.Parameters.AddWithValue("@username", username);
        await using var reader = await command.ExecuteReaderAsync();
        // Samma kolumner som GetByEmail, så att användaren blir likadan hur man än loggar in
        return await reader.ReadAsync()
            ? new User(
                reader.GetInt32("id"),
                reader.GetString("email"),
                reader.GetString("password_hash"),
                reader.GetString("username"),
                reader.GetBoolean("is_admin"))
            : null;
    }

    public async Task<User?> GetById(int id)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT id, email, password_hash, username, is_admin FROM `Användare` WHERE id = @id;", connection);
        command.Parameters.AddWithValue("@id", id);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync()
            ? new User(
                reader.GetInt32("id"),
                reader.GetString("email"),
                reader.GetString("password_hash"),
                reader.IsDBNull(reader.GetOrdinal("username")) ? null : reader.GetString("username"),
                reader.GetBoolean("is_admin"))
            : null;
    }

   public async Task<User> Create(
    string username,
    string email,
    string passwordHash)
{
    await using var connection =
        new MySqlConnection(connectionString);

    await connection.OpenAsync();

    await using var command = new MySqlCommand(
        "INSERT INTO `Användare` (username, email, password_hash) VALUES (@username, @email, @password);",
        connection);

    command.Parameters.AddWithValue("@username", username);
    command.Parameters.AddWithValue("@email", email);
    command.Parameters.AddWithValue("@password", passwordHash);

    await command.ExecuteNonQueryAsync();

    return new User(
        checked((int)command.LastInsertedId),
        email,
        passwordHash,
        username,
        false);
}
}
