using MySqlConnector;
using SimpleAuctions.Models;

namespace SimpleAuctions.Repositories;

public class AuctionRepository(IConfiguration configuration)
{
    private readonly string connectionString = configuration.GetConnectionString("AuctionDatabase")
        ?? throw new InvalidOperationException("Missing ConnectionStrings:AuctionDatabase.");

    
    public async Task<List<Auction>> GetAll(
        bool includeEnded,
        string sortBy,
        string sortOrder,
        DateTimeOffset now)
    {
        string orderColumn = sortBy switch
        {
            "ending" => "a.end_time",
            "name" => "a.name",
            "currentbid" => "COALESCE(b.highest_bid, a.start_price)",
            "bidcount" => "COALESCE(b.bid_count, 0)",
            "seller" => "seller.username",
            _ => throw new ArgumentOutOfRangeException(nameof(sortBy))
        };

        string direction = sortOrder switch
        {
            "asc" => "ASC",
            "desc" => "DESC",
            _ => throw new ArgumentOutOfRangeException(nameof(sortOrder))
        };

        string endedFilter = includeEnded ? "" : "WHERE a.end_time >= @now";

        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();

        // ReadAuction läser start_price och description, så de måste finnas med i SELECT
        await using var command = new MySqlCommand($"""
            SELECT a.id, a.name, a.end_time, a.seller_id, a.start_price, a.description
            FROM `Auktioner` AS a
            JOIN `Användare` AS seller ON seller.id = a.seller_id
            LEFT JOIN (
                SELECT auction_id, MAX(amount) AS highest_bid, COUNT(*) AS bid_count
                FROM `Bud`
                GROUP BY auction_id
            ) AS b ON b.auction_id = a.id
            {endedFilter}
            ORDER BY {orderColumn} {direction}, a.id ASC;
            """, connection);

        if (!includeEnded)
            command.Parameters.AddWithValue("@now", now.UtcDateTime);

        await using var reader = await command.ExecuteReaderAsync();

        List<Auction> auctions = [];
        while (await reader.ReadAsync())
            auctions.Add(ReadAuction(reader));

        return auctions;
    }

    public async Task<Auction?> GetById(int id)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT id, name, end_time, seller_id, start_price, description FROM `Auktioner` WHERE id = @id;",
            connection);
        command.Parameters.AddWithValue("@id", id);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadAuction(reader) : null;
    }

    
    public async Task<bool> DeleteWithBids(int id)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await using (var deleteBids = new MySqlCommand(
            "DELETE FROM `Bud` WHERE auction_id = @id;", connection, transaction))
        {
            deleteBids.Parameters.AddWithValue("@id", id);
            await deleteBids.ExecuteNonQueryAsync();
        }

        await using var deleteAuction = new MySqlCommand(
            "DELETE FROM `Auktioner` WHERE id = @id;", connection, transaction);
        deleteAuction.Parameters.AddWithValue("@id", id);

        var deletedRows = await deleteAuction.ExecuteNonQueryAsync();

        if (deletedRows == 0)
        {
            await transaction.RollbackAsync();
            return false;
        }

        await transaction.CommitAsync();
        return true;
    }

    
    public async Task<Auction> Create(string name, DateTimeOffset endTime, int sellerId,
        decimal startPrice = 0, string? description = null)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("""
            INSERT INTO `Auktioner` (name, end_time, seller_id, start_price, description)
            VALUES (@name, @end, @seller, @startPrice, @description);
            """, connection);
        command.Parameters.AddWithValue("@name", name);
        command.Parameters.AddWithValue("@end", endTime.UtcDateTime);
        command.Parameters.AddWithValue("@seller", sellerId);
        command.Parameters.AddWithValue("@startPrice", startPrice);
        command.Parameters.AddWithValue("@description", (object?)description ?? DBNull.Value);
        await command.ExecuteNonQueryAsync();
        return new Auction(checked((int)command.LastInsertedId), name, endTime.ToUniversalTime(),
            sellerId, startPrice, description);
    }

    // R-34: alla auktioner som en säljare har lagt upp, både pågående och avslutade.
    public async Task<List<Auction>> GetBySeller(int sellerId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT id, name, end_time, seller_id, start_price, description FROM `Auktioner` WHERE seller_id = @sellerId ORDER BY end_time;", connection);
        command.Parameters.AddWithValue("@sellerId", sellerId);
        await using var reader = await command.ExecuteReaderAsync();

        List<Auction> auctions = [];
        while (await reader.ReadAsync())
            auctions.Add(ReadAuction(reader));

        return auctions;
    }

    // R-34: auktioner som användaren har budat på, varje auktion bara en gång.
    public async Task<List<Auction>> GetBidOnBy(int buyerId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT DISTINCT a.id, a.name, a.end_time, a.seller_id, a.start_price, a.description " +
            "FROM `Auktioner` " +
            "AS a JOIN `Bud` AS b ON b.auction_id = a.id WHERE b.buyer_id = @buyerId " +
            "ORDER BY a.end_time;", connection);
        command.Parameters.AddWithValue("@buyerId", buyerId);
        await using var reader = await command.ExecuteReaderAsync();

        List<Auction> auctions = [];
        while (await reader.ReadAsync())
            auctions.Add(ReadAuction(reader));

        return auctions;
    }

    private static Auction ReadAuction(MySqlDataReader reader) => new(
        reader.GetInt32("id"), reader.GetString("name"),
        new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime("end_time"), DateTimeKind.Utc)),
        reader.GetInt32("seller_id"),
        reader.GetDecimal("start_price"),
        reader.IsDBNull(reader.GetOrdinal("description")) ? null : reader.GetString("description"));
}