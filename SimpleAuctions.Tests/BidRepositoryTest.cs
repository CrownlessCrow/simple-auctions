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

    // Gör en auktion ej påbörjad genom att sätta starttiden en dag fram (S3)
    private static async Task StartAuctionLater(int auctionId)
    {
        var connectionString = CreateConfiguration().GetConnectionString("AuctionDatabase");
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();

        await using var command = new MySqlCommand(
            "UPDATE auctions SET start_time = DATE_ADD(UTC_TIMESTAMP(), INTERVAL 1 DAY) WHERE id = @id;", connection);
        command.Parameters.AddWithValue("@id", auctionId);
        await command.ExecuteNonQueryAsync();
    }

    // S3: bud före starttiden nekas
    [Fact]
    public async Task Create_AuctionNotStarted_IsRejected()
    {
        // Arrange
        var repository = new BidRepository(CreateConfiguration());
        var (seller, buyer, auction) = await CreateTestData();

        try
        {
            await StartAuctionLater(auction.Id);

            // Act
            var result = await repository.Create(auction.Id, 100m, buyer.Id);

            // Assert: auktionen finns, men budet nekas
            Assert.True(result.Found);
            Assert.Null(result.Bid);
            Assert.Equal("Auktionen har inte startat än.", result.Error);

            // Assert: inget bud sparades
            Assert.Empty(await repository.GetByAuction(auction.Id));
        }
        finally
        {
            await DeleteTestData(auction, seller, buyer);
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
        Assert.Equal("Auktionen hittades inte.", result.Error);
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
            Assert.Equal("Auktionen har avslutats.", result.Error);

            // Assert: inget bud sparades
            Assert.Empty(await repository.GetByAuction(auction.Id));
        }
        finally
        {
            await DeleteTestData(auction, seller, buyer);
        }
    }

    // R4: nästa bud måste vara minst 1 kr högre än högsta budet
    [Theory]
    [InlineData(100)]     // lika högt som högsta budet
    [InlineData(99)]      // lägre än högsta budet
    [InlineData(100.99)]  // högre, men inte 1 kr högre
    public async Task Create_BidNotOneKrHigher_IsRejected(double amount)
    {
        // Arrange: ett första bud på 100 kr är högsta budet
        var repository = new BidRepository(CreateConfiguration());
        var (seller, buyer, auction) = await CreateTestData();

        try
        {
            var first = await repository.Create(auction.Id, 100m, buyer.Id);
            Assert.NotNull(first.Bid);

            // Act
            var result = await repository.Create(auction.Id, (decimal)amount, buyer.Id);

            // Assert: nekas med R4-felet
            Assert.True(result.Found);
            Assert.Null(result.Bid);
            Assert.Equal("Beloppet måste vara minst 1 kr högre än det högsta budet.", result.Error);

            // Assert: bara det första budet finns kvar
            var bids = await repository.GetByAuction(auction.Id);
            Assert.Single(bids);
        }
        finally
        {
            await DeleteTestData(auction, seller, buyer);
        }
    }

    [Fact]
    public async Task Create_BidExactlyOneKrHigher_IsAccepted()
    {
        // Arrange: högsta budet är 100 kr
        var repository = new BidRepository(CreateConfiguration());
        var (seller, buyer, auction) = await CreateTestData();

        try
        {
            var first = await repository.Create(auction.Id, 100m, buyer.Id);
            Assert.NotNull(first.Bid);

            // Act: exakt 1 kr högre är gränsen och ska godkännas
            var result = await repository.Create(auction.Id, 101m, buyer.Id);

            // Assert
            Assert.Null(result.Error);
            Assert.NotNull(result.Bid);
            Assert.Equal(101m, result.Bid.Amount);
            Assert.Equal(2, (await repository.GetByAuction(auction.Id)).Count);
        }
        finally
        {
            await DeleteTestData(auction, seller, buyer);
        }
    }

    [Fact]
    public async Task GetByAuction_SeveralBids_ReturnsHighestFirst()
    {
        // Arrange: tre stigande bud (varje bud måste vara minst 1 kr högre än det förra)
        var repository = new BidRepository(CreateConfiguration());
        var (seller, buyer, auction) = await CreateTestData();

        try
        {
            await repository.Create(auction.Id, 100m, buyer.Id);
            await repository.Create(auction.Id, 120m, buyer.Id);
            await repository.Create(auction.Id, 150m, buyer.Id);

            // Act
            var bids = await repository.GetByAuction(auction.Id);

            // Assert: högsta budet först
            Assert.Equal(new[] { 150m, 120m, 100m }, bids.Select(b => b.Amount).ToArray());
        }
        finally
        {
            await DeleteTestData(auction, seller, buyer);
        }
    }

    [Fact]
    public async Task Create_TenSameBidsAtTheSameTime_OnlyOneIsSaved()
    {
        // Arrange: ny auktion utan bud
        var repository = new BidRepository(CreateConfiguration());
        var (seller, buyer, auction) = await CreateTestData();

        try
        {
            // Act: 10 likadana bud samtidigt (som 10 dubbelklick), fynd C5-1
            var tasks = Enumerable.Range(0, 10)
                .Select(_ => repository.Create(auction.Id, 100m, buyer.Id));
            var results = await Task.WhenAll(tasks);

            // Assert: bara ett bud godkänns, de andra 9 nekas enligt R4
            Assert.Single(results, r => r.Error is null);
            Assert.Equal(9, results.Count(r => r.Error is not null));
            Assert.All(results.Where(r => r.Error is not null),
                r => Assert.Contains("minst 1 kr högre", r.Error));
            Assert.Single(await repository.GetByAuction(auction.Id));
        }
        finally
        {
            await DeleteTestData(auction, seller, buyer);
        }
    }

        [Fact]
    public async Task Create_FirstBidBelowStartPrice_IsRejected()
    {
        // Arrange: auktion med startpris 100 kr och inga bud
        var configuration = CreateConfiguration();
        var repository = new BidRepository(configuration);
        var users = new UserRepository(configuration);
        var seller = await users.Create($"{Guid.NewGuid()}@testmail.se", "hash-som-testvärde");
        var buyer = await users.Create($"{Guid.NewGuid()}@testmail.se", "hash-som-testvärde");
        var auction = await new AuctionRepository(configuration)
            .Create("Startpris 100", DateTimeOffset.UtcNow.AddDays(3), seller.Id, 100m);

        try
        {
            // Act: 1 öre under startpriset (R3-gränsen)
            var result = await repository.Create(auction.Id, 99.99m, buyer.Id);

            // Assert: nekas och inget sparas
            Assert.Null(result.Bid);
            Assert.Equal("Beloppet måste vara minst startpriset.", result.Error);
            Assert.Empty(await repository.GetByAuction(auction.Id));
        }
        finally
        {
            await DeleteTestData(auction, seller, buyer);
        }
    }

    [Fact]
    public async Task Create_FirstBidExactlyStartPrice_IsAccepted()
    {
        // Arrange: auktion med startpris 100 kr och inga bud
        var configuration = CreateConfiguration();
        var repository = new BidRepository(configuration);
        var users = new UserRepository(configuration);
        var seller = await users.Create($"{Guid.NewGuid()}@testmail.se", "hash-som-testvärde");
        var buyer = await users.Create($"{Guid.NewGuid()}@testmail.se", "hash-som-testvärde");
        var auction = await new AuctionRepository(configuration)
            .Create("Startpris 100", DateTimeOffset.UtcNow.AddDays(3), seller.Id, 100m);

        try
        {
            // Act: exakt startpriset (R3-gränsen)
            var result = await repository.Create(auction.Id, 100m, buyer.Id);

            // Assert: godkänns
            Assert.Null(result.Error);
            Assert.NotNull(result.Bid);
        }
        finally
        {
            await DeleteTestData(auction, seller, buyer);
        }
    }

    // R5: säljaren får inte buda på sin egen auktion (TF-B10)
    [Fact]
    public async Task Create_SellerBidsOnOwnAuction_IsRejected()
    {
        // Arrange
        var repository = new BidRepository(CreateConfiguration());
        var (seller, buyer, auction) = await CreateTestData();

        try
        {
            // Act: säljaren lägger bud på sin egen auktion
            var result = await repository.Create(auction.Id, 100m, seller.Id);

            // Assert: nekas, och inget bud sparas
            Assert.True(result.Found);
            Assert.Null(result.Bid);
            Assert.Equal("Du kan inte buda på din egen auktion.", result.Error);
            Assert.Empty(await repository.GetByAuction(auction.Id));
        }
        finally
        {
            await DeleteTestData(auction, seller, buyer);
        }
    }
}
