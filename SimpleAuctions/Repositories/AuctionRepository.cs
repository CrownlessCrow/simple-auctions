using MySqlConnector;
using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Repositories;

public class AuctionRepository(IConfiguration configuration) : IAuctionRepository
{
    private readonly string connectionString = configuration.GetConnectionString("AuctionDatabase")
        ?? throw new InvalidOperationException("Missing ConnectionStrings:AuctionDatabase.");

    public async Task<List<Auction>> GetAll(AuctionSort sort = AuctionSort.Id, bool activeOnly = false, int? sellerId = null)
    {
        // Bara fasta kolumnnamn kommer in i SQL-frågan, aldrig text från användaren.
        // Namn sorteras i svensk ordning, Å, Ä och Ö efter Z (regel L4).
        // Vid lika namn eller sluttid kommer lägst id först (regel L5).
              string orderBy = sort switch
        {
            AuctionSort.Name => "name COLLATE utf8mb4_sv_0900_ai_ci, id",
            AuctionSort.EndTime => "end_time, id",
            // L12: pris = högsta budet, annars startpriset. Fast SQL-text, inget från användaren.
            AuctionSort.Price => "COALESCE((SELECT MAX(b.amount) FROM bids b WHERE b.auction_id = auctions.id), start_price), id",
            // L13: budstatus = antal bud, flest först. Fast SQL-text, inget från användaren.
            AuctionSort.Bids => "(SELECT COUNT(*) FROM bids b WHERE b.auction_id = auctions.id) DESC, id",
            _ => "id"
        };

        // L2: activeOnly visar bara auktioner vars sluttid ligger efter nu.
        // S4: auktioner som inte har startat räknas inte som aktiva. Utan starttid (NULL) har auktionen startat.
        // L10: sellerId visar bara den säljarens auktioner, både pågående och avslutade.
        // Villkoren slås ihop med AND. sellerId skickas som parameter, aldrig in i SQL-texten.
        List<string> conditions = [];
        if (activeOnly)
        {
            conditions.Add("end_time > UTC_TIMESTAMP(6) AND cancelled = 0");
            conditions.Add("(start_time IS NULL OR start_time <= UTC_TIMESTAMP(6))");
        }
        if (sellerId.HasValue)
            conditions.Add("seller_id = @sellerId");
        string where = conditions.Count > 0 ? "WHERE " + string.Join(" AND ", conditions) + " " : "";

        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            $"SELECT id, name, end_time, start_time, seller_id, cancelled, start_price, description FROM auctions {where}ORDER BY {orderBy};", connection);
        if (sellerId.HasValue)
            command.Parameters.AddWithValue("@sellerId", sellerId.Value);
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
            "SELECT id, name, end_time, start_time, seller_id, cancelled, start_price, description FROM auctions WHERE id = @id;", connection);
        command.Parameters.AddWithValue("@id", id);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadAuction(reader) : null;
    }

    public async Task<Auction> Create(string name, DateTimeOffset endTime, int sellerId, decimal startPrice = 0, string? description = null, DateTimeOffset? startTime = null)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("""
            INSERT INTO auctions (name, end_time, start_time, seller_id, start_price, description)
            VALUES (@name, @end, @startTime, @seller, @start, @desc);
            """, connection);
        command.Parameters.AddWithValue("@name", name);
        command.Parameters.AddWithValue("@end", endTime.UtcDateTime);
        command.Parameters.AddWithValue("@startTime", startTime?.UtcDateTime); // S1: null = startar direkt
        command.Parameters.AddWithValue("@seller", sellerId);
        command.Parameters.AddWithValue("@start", startPrice); // R3: säljarens startpris (0 = inget startpris)
        command.Parameters.AddWithValue("@desc", description); // null = ingen beskrivning
        await command.ExecuteNonQueryAsync();
        return new Auction(checked((int)command.LastInsertedId), name, endTime.ToUniversalTime(), sellerId, false, startPrice,
            description, startTime?.ToUniversalTime());
    }
    // Auktioner där användaren har lagt minst ett bud, även avslutade
    public async Task<List<Auction>> GetByBidder(int buyerId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("""
            SELECT DISTINCT a.id, a.name, a.end_time, a.start_time, a.seller_id, a.cancelled, a.start_price, a.description
            FROM auctions a
            JOIN bids b ON b.auction_id = a.id
            WHERE b.buyer_id = @buyer
            ORDER BY a.end_time, a.id;
            """, connection);
        command.Parameters.AddWithValue("@buyer", buyerId);
        await using var reader = await command.ExecuteReaderAsync();
        List<Auction> auctions = [];
        while (await reader.ReadAsync())
            auctions.Add(ReadAuction(reader));
        return auctions;
    }

    private static Auction ReadAuction(MySqlDataReader reader) => new(
        reader.GetInt32("id"), reader.GetString("name"),
        new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime("end_time"), DateTimeKind.Utc)),
        reader.GetInt32("seller_id"), reader.GetBoolean("cancelled"), reader.GetDecimal("start_price"),
        reader.IsDBNull(reader.GetOrdinal("description")) ? null : reader.GetString("description"),
        reader.IsDBNull(reader.GetOrdinal("start_time"))
            ? null // S1: ingen starttid, auktionen startar direkt
            : new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime("start_time"), DateTimeKind.Utc)));


    public async Task<bool> Cancel(int id)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "UPDATE auctions SET cancelled = 1 WHERE id = @id;", connection);
        command.Parameters.AddWithValue("@id", id);
        return await command.ExecuteNonQueryAsync() > 0;
    }
}