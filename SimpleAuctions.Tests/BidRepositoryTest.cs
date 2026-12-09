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

    // Gör en auktion avslutad genom att flytta sluttiden bakåt (AuctionRepository.Create vill ha en framtida tid)
    private static async Task EndAuction(int auctionId)
    {
        var connectionString = CreateConfiguration().GetConnectionString("AuctionDatabase");
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();

        await using var command = new MySqlCommand(
            "UPDATE auctions SET end_time = DATE_SUB(UTC_TIMESTAMP(), INTERVAL 1 HOUR) WHERE id = @id;", connection);
        command.Parameters.AddWithValue("@id", auctionId);
        await command.ExecuteNonQueryAsync();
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

    [Fact]
    public async Task Create_ValidBid_IsSavedAndCanBeListed()
    {
        // Arrange
        var repository = new BidRepository(CreateConfiguration());
        var (seller, buyer, auction) = await CreateTestData();

        try
        {
            // Act
            var result = await repository.Create(auction.Id, 100m, buyer.Id);

            // Assert: svaret från Create
            Assert.True(result.Found);
            Assert.Null(result.Error);
            Assert.NotNull(result.Bid);
            Assert.Equal(100m, result.Bid.Amount);
            Assert.Equal(buyer.Id, result.Bid.BuyerId);
            Assert.Equal(auction.Id, result.Bid.AuctionId);

            // Assert: budet finns på riktigt i databasen
            var bids = await repository.GetByAuction(auction.Id);
            var saved = Assert.Single(bids);
            Assert.Equal(result.Bid.Id, saved.Id);
            Assert.Equal(100m, saved.Amount);
            Assert.Equal(buyer.Id, saved.BuyerId);
        }
        finally
        {
            await DeleteTestData(auction, seller, buyer);
        }
    }

    [Fact]
    public async Task Create_AuctionDoesNotExist_ReturnsNotFound()
    {
        // Arrange: ett negativt id kan aldrig finnas (AUTO_INCREMENT börjar på 1)
        var repository = new BidRepository(CreateConfiguration());

        // Act
        var result = await repository.Create(-1, 100m, 1);

        // Assert
        Assert.False(result.Found);
        Assert.Null(result.Bid);
        Assert.Equal("Auction not found.", result.Error);
    }

    [Fact]
    public async Task Create_EndedAuction_IsRejected()
    {
        // Arrange
        var repository = new BidRepository(CreateConfiguration());
        var (seller, buyer, auction) = await CreateTestData();

        try
        {
            await EndAuction(auction.Id);

            // Act
            var result = await repository.Create(auction.Id, 100m, buyer.Id);

            // Assert: auktionen finns, men budet nekas
            Assert.True(result.Found);
            Assert.Null(result.Bid);
            Assert.Equal("Auction has ended.", result.Error);

            // Assert: inget bud sparades
            Assert.Empty(await repository.GetByAuction(auction.Id));
        }
        finally
        {
            await DeleteTestData(auction, seller, buyer);
        }
    }
}
