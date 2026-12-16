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
            SELECT id, amount, time, buyer_id, auction_id FROM bids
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
        await using var transaction = await connection.BeginTransactionAsync();

        DateTimeOffset endTime;
        bool cancelled;
        decimal startPrice;
        DateTimeOffset? startTime;
        await using (var command = new MySqlCommand(
        "SELECT end_time, start_time, cancelled, seller_id, start_price FROM auctions WHERE id = @id FOR UPDATE;", connection, transaction))
        {
            command.Parameters.AddWithValue("@id", auctionId);
            await using var reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                return (null, "Auktionen hittades inte.", false);
            cancelled = reader.GetBoolean("cancelled");
            if (cancelled)
                return (null, "Auktionen är avbruten.", true);
            if (reader.GetInt32("seller_id") == buyerId)
                return (null, BidRules.OwnAuctionError, true);
            endTime = new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime("end_time"), DateTimeKind.Utc));
            startPrice = reader.GetDecimal("start_price"); // R3
            startTime = reader.IsDBNull(reader.GetOrdinal("start_time"))
                ? null // S1: ingen starttid, auktionen startar direkt
                : new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime("start_time"), DateTimeKind.Utc));
        }

        if (endTime <= DateTimeOffset.UtcNow)
            return (null, "Auktionen har avslutats.", true);

        if (startTime > DateTimeOffset.UtcNow) // S3
            return (null, "Auktionen har inte startat än.", true);

        decimal? highestBid;
        await using (var maxCommand = new MySqlCommand(
            "SELECT MAX(amount) FROM bids WHERE auction_id = @id;", connection, transaction))
        {
            maxCommand.Parameters.AddWithValue("@id", auctionId);
            var max = await maxCommand.ExecuteScalarAsync();
            highestBid = max is null or DBNull ? null : Convert.ToDecimal(max);
        }

        string? error = BidRules.Validate(amount, highestBid, startPrice);
        if (error is not null)
            return (null, error, true);

        var now = DateTimeOffset.UtcNow;
        await using var insert = new MySqlCommand("""
            INSERT INTO bids (amount, time, buyer_id, auction_id)
            VALUES (@amount, @time, @buyer, @auction);
            """, connection, transaction);
        insert.Parameters.AddWithValue("@amount", amount);
        insert.Parameters.AddWithValue("@time", now.UtcDateTime);
        insert.Parameters.AddWithValue("@buyer", buyerId);
        insert.Parameters.AddWithValue("@auction", auctionId);
        await insert.ExecuteNonQueryAsync();

        var bid = new Bid(checked((int)insert.LastInsertedId), amount, now, buyerId, auctionId);
        await transaction.CommitAsync();
        return (bid, null, true);
    }
}