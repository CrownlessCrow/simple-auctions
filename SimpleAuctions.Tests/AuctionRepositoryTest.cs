using Microsoft.Extensions.Configuration;
using SimpleAuctions.Repositories;
using SimpleAuctions.Rules;
using MySqlConnector;

namespace SimpleAuctions.Tests;

public class AuctionRepositoryTest
{
    private static IConfigurationRoot CreateConfiguration()
    {
        var connectionString = Environment.GetEnvironmentVariable("TEST_AUCTION_DB")
           ?? throw new InvalidOperationException("Missing TEST_AUCTION_DB.");

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:AuctionDatabase"] = connectionString
            })
            .Build();

        return configuration;
    }
    private static AuctionRepository CreateRepository()
    {
        var configuration = CreateConfiguration();
        return new AuctionRepository(configuration);
    }

    private static async Task DeleteTestData(int auctionId, int userId)
    {
        // koppla till testdatabasen
        var connectionString = CreateConfiguration().GetConnectionString("AuctionDatabase");
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();

        // tar bort en auktion
        await using var deleteAuction = new MySqlCommand(
            "DELETE FROM auctions WHERE id = @id;", connection);
        deleteAuction.Parameters.AddWithValue("@id", auctionId);
        await deleteAuction.ExecuteNonQueryAsync();

        // tar bort en användare
        await using var deleteUser = new MySqlCommand(
            "DELETE FROM users WHERE id = @userId;", connection);
        deleteUser.Parameters.AddWithValue("@userId", userId);
        await deleteUser.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task GetById_UnknownId_ReturnsNull()
    {
        //Arrange
        var repository = CreateRepository();

        //Act
        var auction = await repository.GetById(-1);

        //Assert
        Assert.Null(auction);
    }

    [Fact]
    public async Task Create_NewAuction_NewAuctionCreated()
    {
        // Arrange
        var repository = CreateRepository();
        var userRepository = new UserRepository(CreateConfiguration());
        string email = $"{Guid.NewGuid()}@testmail.se";
        var user = await userRepository.Create(email, "12345678");
        var name = "Treväxlad cykel";
        var endTime = DateTimeOffset.UtcNow.AddDays(3);

        // Act
        var auction = await repository.Create(name, endTime, user.Id);

        try
        {
            var savedAuction = await repository.GetById(auction.Id);

            // Assert 
            Assert.NotNull(savedAuction);
            Assert.Equal(name, savedAuction.Name);
            Assert.Equal(user.Id, savedAuction.SellerId);
        }
        finally
        {
            await DeleteTestData(auction.Id, user.Id);
        }
    }

    [Fact]
    public async Task Create_EndTimeWithOffset_ReturnsSameInstantInUtc()
    {
        // Arrange
        var repository = CreateRepository();
        var userRepository = new UserRepository(CreateConfiguration());
        string email = $"{Guid.NewGuid()}@testmail.se";
        var user = await userRepository.Create(email, "12345678");
        var name = "Treväxlad cykel";
        var endTime = new DateTimeOffset(2030, 12, 12, 11, 00, 00, TimeSpan.FromHours(1));

        // Act
        var auction = await repository.Create(name, endTime, user.Id);

        try
        {
            var savedAuction = await repository.GetById(auction.Id);

            // Assert 
            Assert.NotNull(savedAuction);
            Assert.Equal(endTime, savedAuction.EndTime);
            Assert.Equal(TimeSpan.Zero, savedAuction.EndTime.Offset);
        }
        finally
        {
            await DeleteTestData(auction.Id, user.Id);
        }
    }

    [Fact]
    public async Task Cancel_ExistingAuction_SetsCancelledToTrue()
    {
        // Arrange - förberedder
        var repository = CreateRepository();
        var userRepository = new UserRepository(CreateConfiguration());
        string email = $"{Guid.NewGuid()}@testmail.se";
        var user = await userRepository.Create(email, "12345678");
        var auction = await repository.Create("Treväxlad cykel", DateTimeOffset.UtcNow.AddDays(3), user.Id);

        try
        {
            Assert.False(auction.Cancelled);

            // Act - genomför
            await repository.Cancel(auction.Id);
            var cancelledAuction = await repository.GetById(auction.Id);

            // Assert - kontrollera
            Assert.NotNull(cancelledAuction);
            Assert.True(cancelledAuction.Cancelled);
        }
        finally
        {
            await DeleteTestData(auction.Id, user.Id);
        }
    }

    // Tar bort alla auktioner för en säljare och sedan säljaren
    private static async Task DeleteSellerAndAuctions(int userId)
    {
        var connectionString = CreateConfiguration().GetConnectionString("AuctionDatabase");
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();

        await using var deleteAuctions = new MySqlCommand(
            "DELETE FROM auctions WHERE seller_id = @userId;", connection);
        deleteAuctions.Parameters.AddWithValue("@userId", userId);
        await deleteAuctions.ExecuteNonQueryAsync();

        await using var deleteUser = new MySqlCommand(
            "DELETE FROM users WHERE id = @userId;", connection);
        deleteUser.Parameters.AddWithValue("@userId", userId);
        await deleteUser.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task GetAll_SortByName_FollowsSwedishAlphabet()
    {
        // Arrange: skapas i fel ordning med flit (regel L4, bugg C7-3)
        var repository = CreateRepository();
        var userRepository = new UserRepository(CreateConfiguration());
        var user = await userRepository.Create($"{Guid.NewGuid()}@testmail.se", "12345678");
        string tag = Guid.NewGuid().ToString("N");
        var endTime = DateTimeOffset.UtcNow.AddDays(3);
        string[] created = { "Örn", "Zebra", "Åsna", "Apa", "Älg" };

        try
        {
            foreach (var name in created)
                await repository.Create($"{name} {tag}", endTime, user.Id);

            // Act
            var auctions = await repository.GetAll(AuctionSort.Name);

            // Assert: bara testets egna auktioner, i svensk ordning
            var names = auctions.Where(a => a.Name.EndsWith(tag)).Select(a => a.Name.Split(' ')[0]).ToList();
            Assert.Equal(new[] { "Apa", "Zebra", "Åsna", "Älg", "Örn" }, names);
        }
        finally
        {
            await DeleteSellerAndAuctions(user.Id);
        }
    }

    [Fact]
    public async Task GetAll_SortByEndTime_EarliestFirstAndSameEndTimeById()
    {
        // Arrange: två auktioner med samma sluttid (regel L5 och L9)
        var repository = CreateRepository();
        var userRepository = new UserRepository(CreateConfiguration());
        var user = await userRepository.Create($"{Guid.NewGuid()}@testmail.se", "12345678");
        var sameTime = new DateTimeOffset(2031, 1, 1, 12, 0, 0, TimeSpan.Zero);

        try
        {
            var late = await repository.Create("Sen", sameTime.AddDays(1), user.Id);
            var first = await repository.Create("Samma tid 1", sameTime, user.Id);
            var second = await repository.Create("Samma tid 2", sameTime, user.Id);
            var early = await repository.Create("Tidig", sameTime.AddDays(-1), user.Id);

            // Act
            var auctions = await repository.GetAll(AuctionSort.EndTime);

            // Assert: hela listan är stigande på sluttid
            for (int i = 1; i < auctions.Count; i++)
                Assert.True(auctions[i - 1].EndTime <= auctions[i].EndTime,
                    $"Auktion {auctions[i].Id} har tidigare sluttid än auktion {auctions[i - 1].Id}");

            // och testets auktioner kommer i rätt ordning, lägst id först vid samma tid
            var ids = auctions.Where(a => a.SellerId == user.Id).Select(a => a.Id).ToList();
            Assert.Equal(new[] { early.Id, first.Id, second.Id, late.Id }, ids);
        }
        finally
        {
            await DeleteSellerAndAuctions(user.Id);
        }
    }

    [Fact]
    public async Task GetAll_WithoutSort_OrderedById()
    {
        // Arrange (regel L8)
        var repository = CreateRepository();

        // Act
        var auctions = await repository.GetAll();

        // Assert
        Assert.NotEmpty(auctions);
        Assert.Equal(auctions.Select(a => a.Id).Order(), auctions.Select(a => a.Id));
    }

    [Fact]
    public async Task GetAll_WithSellerId_ReturnsOnlyThatSellersAuctions()
    {
        // Arrange: två säljare, A har en pågående och en avslutad auktion, B har en pågående (regel L10)
        var repository = CreateRepository();
        var userRepository = new UserRepository(CreateConfiguration());
        var sellerA = await userRepository.Create($"{Guid.NewGuid()}@testmail.se", "12345678");
        var sellerB = await userRepository.Create($"{Guid.NewGuid()}@testmail.se", "12345678");

        try
        {
            var aOngoing = await repository.Create("A pågående", DateTimeOffset.UtcNow.AddDays(3), sellerA.Id);
            var aEnded = await repository.Create("A avslutad", DateTimeOffset.UtcNow.AddDays(-1), sellerA.Id);
            var bOngoing = await repository.Create("B pågående", DateTimeOffset.UtcNow.AddDays(3), sellerB.Id);

            // Act: bara A:s auktioner (regel L10)
            var auctions = await repository.GetAll(sellerId: sellerA.Id);

            // Assert: A:s båda finns med, B:s finns inte, och alla har A som säljare
            var ids = auctions.Select(a => a.Id).ToList();
            Assert.Contains(aOngoing.Id, ids);
            Assert.Contains(aEnded.Id, ids);
            Assert.DoesNotContain(bOngoing.Id, ids);
            Assert.All(auctions, a => Assert.Equal(sellerA.Id, a.SellerId));
            Assert.Equal(2, auctions.Count);
        }
        finally
        {
            await DeleteSellerAndAuctions(sellerA.Id);
            await DeleteSellerAndAuctions(sellerB.Id);
        }
    }

    [Fact]
    public async Task GetAll_ActiveOnly_ReturnsOnlyAuctionsEndingAfterNow()
    {
        // Arrange (regel L2)
        var repository = CreateRepository();

        // Act
        var auctions = await repository.GetAll(activeOnly: true);

        // Assert
        Assert.NotEmpty(auctions);
        Assert.All(auctions, a => Assert.True(a.EndTime > DateTimeOffset.UtcNow));
    }

    [Fact]
    public async Task GetAll_ActiveOnlyAndSellerId_ReturnsOnlySellersActiveAuctions()
    {
        // Arrange: två säljare, A har en pågående och en avslutad auktion, B har en pågående (regel L2 och L10)
        var repository = CreateRepository();
        var userRepository = new UserRepository(CreateConfiguration());
        var sellerA = await userRepository.Create($"{Guid.NewGuid()}@testmail.se", "12345678");
        var sellerB = await userRepository.Create($"{Guid.NewGuid()}@testmail.se", "12345678");

        try
        {
            var aOngoing = await repository.Create("A pågående", DateTimeOffset.UtcNow.AddDays(3), sellerA.Id);
            var aEnded = await repository.Create("A avslutad", DateTimeOffset.UtcNow.AddDays(-1), sellerA.Id);
            var bOngoing = await repository.Create("B pågående", DateTimeOffset.UtcNow.AddDays(3), sellerB.Id);

            // Act: bara A:s pågående auktioner, båda filtren samtidigt (regel L2 och L10)
            var auctions = await repository.GetAll(activeOnly: true, sellerId: sellerA.Id);

            // Assert: bara A:s pågående finns med, varken A:s avslutade eller B:s pågående
            var ids = auctions.Select(a => a.Id).ToList();
            Assert.Equal([aOngoing.Id], ids);
            Assert.DoesNotContain(aEnded.Id, ids);
            Assert.DoesNotContain(bOngoing.Id, ids);
        }
        finally
        {
            await DeleteSellerAndAuctions(sellerA.Id);
            await DeleteSellerAndAuctions(sellerB.Id);
        }
    }
}
