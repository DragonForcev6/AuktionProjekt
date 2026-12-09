using MySqlConnector;
using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Repositories;

public class BidRepository(IConfiguration configuration)
{
    private readonly string connectionString = configuration.GetConnectionString("AuctionDatabase")
        ?? throw new InvalidOperationException("Missing ConnectionStrings:AuctionDatabase.");

    public async Task<List<Bid>> GetByAuction(int auctionId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("""
            SELECT id, amount, time, buyer_id, auction_id FROM `Bud`
            WHERE auction_id = @auction ORDER BY amount DESC, id;
            """, connection);
        command.Parameters.AddWithValue("@auction", auctionId);
        await using var reader = await command.ExecuteReaderAsync();
        List<Bid> bids = [];
        while (await reader.ReadAsync())
            bids.Add(new Bid(reader.GetInt32("id"), reader.GetDecimal("amount"),
                new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime("time"), DateTimeKind.Utc)),
                reader.GetInt32("buyer_id"), reader.GetInt32("auction_id")));
        return bids;
    }

    public async Task<(Bid? Bid, string? Error, bool Found)> Create(int auctionId, decimal amount, int buyerId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using (var command = new MySqlCommand(
            "SELECT id FROM `Auktioner` WHERE id = @id;", connection))
        {
            command.Parameters.AddWithValue("@id", auctionId);
            if (await command.ExecuteScalarAsync() is null)
                return (null, "Auction not found.", false);
        }

        // AV-05, R-06: hämta högsta budet så att regeln kan jämföra med det
        decimal? highestBid;
        await using (var max = new MySqlCommand(
            "SELECT MAX(amount) FROM `Bud` WHERE auction_id = @id;", connection))
        {
            max.Parameters.AddWithValue("@id", auctionId);
            var value = await max.ExecuteScalarAsync();
            highestBid = value is null or DBNull ? null : Convert.ToDecimal(value);
        }

        string? error = BidRules.Validate(amount, highestBid);
        if (error is not null)
            return (null, error, true);

        var now = DateTimeOffset.UtcNow;
        await using var insert = new MySqlCommand("""
            INSERT INTO `Bud` (amount, time, buyer_id, auction_id)
            VALUES (@amount, @time, @buyer, @auction);
            """, connection);
        insert.Parameters.AddWithValue("@amount", amount);
        insert.Parameters.AddWithValue("@time", now.UtcDateTime);
        insert.Parameters.AddWithValue("@buyer", buyerId);
        insert.Parameters.AddWithValue("@auction", auctionId);
        await insert.ExecuteNonQueryAsync();
        var bid = new Bid(checked((int)insert.LastInsertedId), amount, now, buyerId, auctionId);
        return (bid, null, true);
    }
}
