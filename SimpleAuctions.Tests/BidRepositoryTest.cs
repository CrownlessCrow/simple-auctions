namespace SimpleAuctions.Tests;

using Microsoft.Extensions.Configuration;
using MySqlConnector;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using Xunit;

public class BidRepositoryTest
{
    // Läser anslutningen från miljövariabeln TEST_AUCTION_DB
    private static IConfigurationRoot CreateConfiguration()
    {
        var connectionString = Environment.GetEnvironmentVariable("TEST_AUCTION_DB")
            ?? throw new InvalidOperationException("Missing TEST_AUCTION_DB.");

        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:AuctionDatabase"] = connectionString
            })
            .Build();
    }

    // Ett bud kräver en säljare, en köpare och en auktion (främmande nycklar i databasen)
    private static async Task<(User Seller, User Buyer, Auction Auction)> CreateTestData()
    {
        var configuration = CreateConfiguration();
        var users = new UserRepository(configuration);
        var auctions = new AuctionRepository(configuration);

        var seller = await users.Create($"{Guid.NewGuid()}@testmail.se", "hash-som-testvärde");
        var buyer = await users.Create($"{Guid.NewGuid()}@testmail.se", "hash-som-testvärde");
        var auction = await auctions.Create("Testauktion", DateTimeOffset.UtcNow.AddDays(3), seller.Id);

        return (seller, buyer, auction);
    }

    // Tar bort testdatan i rätt ordning: det som pekar på något raderas först (bud, auktion, användare)
    private static async Task DeleteTestData(Auction auction, User seller, User buyer)
    {
        var connectionString = CreateConfiguration().GetConnectionString("AuctionDatabase");
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();

        await using (var deleteBids = new MySqlCommand(
            "DELETE FROM bids WHERE auction_id = @auctionId;", connection))
        {
            deleteBids.Parameters.AddWithValue("@auctionId", auction.Id);
            await deleteBids.ExecuteNonQueryAsync();
        }

        await using (var deleteAuction = new MySqlCommand(
            "DELETE FROM auctions WHERE id = @id;", connection))
        {
            deleteAuction.Parameters.AddWithValue("@id", auction.Id);
            await deleteAuction.ExecuteNonQueryAsync();
        }

        await using (var deleteUsers = new MySqlCommand(
            "DELETE FROM users WHERE id IN (@sellerId, @buyerId);", connection))
        {
            deleteUsers.Parameters.AddWithValue("@sellerId", seller.Id);
            deleteUsers.Parameters.AddWithValue("@buyerId", buyer.Id);
            await deleteUsers.ExecuteNonQueryAsync();
        }
    }

    [Fact]
    public async Task GetByAuction_AuctionWithoutBids_ReturnsEmptyList()
    {
        // Arrange
        var repository = new BidRepository(CreateConfiguration());
        var (seller, buyer, auction) = await CreateTestData();

        try
        {
            // Act
            var bids = await repository.GetByAuction(auction.Id);

            // Assert
            Assert.Empty(bids);
        }
        finally
        {
            await DeleteTestData(auction, seller, buyer);
        }
    }
}
