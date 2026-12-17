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

    // S1 och S5: starttiden sparas och kan läsas tillbaka, i UTC
    [Fact]
    public async Task Create_WithStartTime_StartTimeIsSavedInUtc()
    {
        // Arrange
        var repository = CreateRepository();
        var userRepository = new UserRepository(CreateConfiguration());
        var user = await userRepository.Create($"{Guid.NewGuid()}@testmail.se", "12345678");
        var startTime = new DateTimeOffset(2030, 12, 10, 11, 0, 0, TimeSpan.FromHours(1));
        var endTime = new DateTimeOffset(2030, 12, 12, 11, 0, 0, TimeSpan.FromHours(1));

        try
        {
            // Act
            var auction = await repository.Create("Treväxlad cykel", endTime, user.Id, startTime: startTime);
            var savedAuction = await repository.GetById(auction.Id);

            // Assert: samma tidpunkt i svaret från Create och i databasen
            Assert.Equal(startTime, auction.StartTime);
            Assert.NotNull(savedAuction);
            Assert.Equal(startTime, savedAuction.StartTime);
            Assert.Equal(TimeSpan.Zero, savedAuction.StartTime!.Value.Offset);
        }
        finally
        {
            await DeleteSellerAndAuctions(user.Id);
        }
    }

    // S1: utan starttid är StartTime null, auktionen startar direkt
    [Fact]
    public async Task Create_WithoutStartTime_StartTimeIsNull()
    {
        // Arrange
        var repository = CreateRepository();
        var userRepository = new UserRepository(CreateConfiguration());
        var user = await userRepository.Create($"{Guid.NewGuid()}@testmail.se", "12345678");

        try
        {
            // Act
            var auction = await repository.Create("Treväxlad cykel", DateTimeOffset.UtcNow.AddDays(3), user.Id);
            var savedAuction = await repository.GetById(auction.Id);

            // Assert
            Assert.Null(auction.StartTime);
            Assert.NotNull(savedAuction);
            Assert.Null(savedAuction.StartTime);
        }
        finally
        {
            await DeleteSellerAndAuctions(user.Id);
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
    public async Task GetByBidder_ReturnsAuctionsWithOwnBids_IncludingEnded()
    {
        // Arrange: en säljare, en budgivare och tre auktioner
        var repository = CreateRepository();
        var users = new UserRepository(CreateConfiguration());
        var seller = await users.Create($"{Guid.NewGuid()}@testmail.se", "12345678");
        var buyer = await users.Create($"{Guid.NewGuid()}@testmail.se", "12345678");

        var active = await repository.Create("Pågående med bud", DateTimeOffset.UtcNow.AddDays(2), seller.Id);
        var ended = await repository.Create("Avslutad med bud", DateTimeOffset.UtcNow.AddDays(-1), seller.Id);
        var noBid = await repository.Create("Utan bud", DateTimeOffset.UtcNow.AddDays(2), seller.Id);

        try
        {
            await InsertBid(active.Id, buyer.Id, 100m);
            await InsertBid(ended.Id, buyer.Id, 50m);

            // Act
            var auctions = await repository.GetByBidder(buyer.Id);

            // Assert: båda auktionerna med bud, även den avslutade, men inte den utan bud
            var ids = auctions.Select(a => a.Id).ToList();
            Assert.Contains(active.Id, ids);
            Assert.Contains(ended.Id, ids);
            Assert.DoesNotContain(noBid.Id, ids);
        }
        finally
        {
            await DeleteBidsAuctionsAndUsers(seller.Id, buyer.Id);
        }
    }

    // Lägger in ett bud direkt i databasen, så att även avslutade auktioner kan få bud i testet
    private static async Task InsertBid(int auctionId, int buyerId, decimal amount)
    {
        var connectionString = CreateConfiguration().GetConnectionString("AuctionDatabase");
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "INSERT INTO bids (amount, `time`, buyer_id, auction_id) VALUES (@amount, UTC_TIMESTAMP(), @buyer, @auction);", connection);
        command.Parameters.AddWithValue("@amount", amount);
        command.Parameters.AddWithValue("@buyer", buyerId);
        command.Parameters.AddWithValue("@auction", auctionId);
        await command.ExecuteNonQueryAsync();
    }

    // Städar i rätt ordning: bud, auktioner, användare
    private static async Task DeleteBidsAuctionsAndUsers(int sellerId, int buyerId)
    {
        var connectionString = CreateConfiguration().GetConnectionString("AuctionDatabase");
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        foreach (var sql in new[]
        {
            "DELETE FROM bids WHERE buyer_id = @buyer;",
            "DELETE FROM auctions WHERE seller_id = @seller;",
            "DELETE FROM users WHERE id IN (@seller, @buyer);"
        })
        {
            await using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@seller", sellerId);
            command.Parameters.AddWithValue("@buyer", buyerId);
            await command.ExecuteNonQueryAsync();
        }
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

    // S4: ?status=active visar inte auktioner som inte har startat
    [Fact]
    public async Task GetAll_ActiveOnly_ExcludesNotStartedAuctions()
    {
        // Arrange: en utan starttid, en som startade för en timme sedan och en som startar i morgon
        var repository = CreateRepository();
        var userRepository = new UserRepository(CreateConfiguration());
        var user = await userRepository.Create($"{Guid.NewGuid()}@testmail.se", "12345678");
        var now = DateTimeOffset.UtcNow;
        var endTime = now.AddDays(3);

        try
        {
            var noStartTime = await repository.Create("Utan starttid", endTime, user.Id);
            var started = await repository.Create("Har startat", endTime, user.Id, startTime: now.AddHours(-1));
            var notStarted = await repository.Create("Ej påbörjad", endTime, user.Id, startTime: now.AddDays(1));

            // Act
            var active = await repository.GetAll(activeOnly: true, sellerId: user.Id);
            var all = await repository.GetAll(sellerId: user.Id);

            // Assert: den ej påbörjade saknas bland de aktiva, men finns i hela listan (L1)
            Assert.Equal(new[] { noStartTime.Id, started.Id }, active.Select(a => a.Id).ToArray());
            Assert.Equal(new[] { noStartTime.Id, started.Id, notStarted.Id }, all.Select(a => a.Id).ToArray());
        }
        finally
        {
            await DeleteSellerAndAuctions(user.Id);
        }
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
        [Fact]
    public async Task Create_WithDescription_DescriptionIsSavedAndReadBack()
    {
        // Arrange
        var repository = CreateRepository();
        var user = await new UserRepository(CreateConfiguration()).Create($"{Guid.NewGuid()}@testmail.se", "12345678");
        var description = "Gitarr i bra skick, ny sadel och nya strängar.";

        // Act
        var auction = await repository.Create("Gitarr", DateTimeOffset.UtcNow.AddDays(3), user.Id, 0m, description);

        try
        {
            var saved = await repository.GetById(auction.Id);

            // Assert: beskrivningen sparas och kan läsas tillbaka
            Assert.NotNull(saved);
            Assert.Equal(description, saved.Description);
        }
        finally
        {
            await DeleteTestData(auction.Id, user.Id);
        }
    }

    [Fact]
    public async Task Create_WithoutDescription_DescriptionIsNull()
    {
        // Arrange
        var repository = CreateRepository();
        var user = await new UserRepository(CreateConfiguration()).Create($"{Guid.NewGuid()}@testmail.se", "12345678");

        // Act: ingen beskrivning skickas (frivillig)
        var auction = await repository.Create("Utan beskrivning", DateTimeOffset.UtcNow.AddDays(3), user.Id);

        try
        {
            var saved = await repository.GetById(auction.Id);

            // Assert
            Assert.NotNull(saved);
            Assert.Null(saved.Description);
        }
        finally
        {
            await DeleteTestData(auction.Id, user.Id);
        }
    }
        [Fact]
    public async Task GetAll_SortByPrice_CheapestFirstUsingHighestBidOrStartPrice()
    {
        // Arrange: pris = högsta budet, eller startpriset om bud saknas (regel L12)
        var repository = CreateRepository();
        var users = new UserRepository(CreateConfiguration());
        var seller = await users.Create($"{Guid.NewGuid()}@testmail.se", "12345678");
        var buyer = await users.Create($"{Guid.NewGuid()}@testmail.se", "12345678");
        var endTime = DateTimeOffset.UtcNow.AddDays(3);

        try
        {
            var withBid = await repository.Create("Bud 600", endTime, seller.Id, 100m);      // pris 600 (budet)
            var fiveA = await repository.Create("Femhundra A", endTime, seller.Id, 500m);   // pris 500
            var cheap = await repository.Create("Billig", endTime, seller.Id, 50m);         // pris 50
            var fiveB = await repository.Create("Femhundra B", endTime, seller.Id, 500m);   // pris 500, högre id än A
            await InsertBid(withBid.Id, buyer.Id, 600m);

            // Act
            var auctions = await repository.GetAll(AuctionSort.Price);

            // Assert: billigast först, budet räknas, lika pris sorteras på id (L5)
            var ids = auctions.Where(a => a.SellerId == seller.Id).Select(a => a.Id).ToList();
            Assert.Equal(new[] { cheap.Id, fiveA.Id, fiveB.Id, withBid.Id }, ids);
        }
        finally
        {
            await DeleteBidsAuctionsAndUsers(seller.Id, buyer.Id);
        }
    }
        [Fact]
    public async Task GetAll_SortByBids_MostBidsFirstAndSameCountById()
    {
        // Arrange: budstatus = antal bud, flest först, lika antal på id (regel L13)
        var repository = CreateRepository();
        var users = new UserRepository(CreateConfiguration());
        var seller = await users.Create($"{Guid.NewGuid()}@testmail.se", "12345678");
        var buyer = await users.Create($"{Guid.NewGuid()}@testmail.se", "12345678");
        var endTime = DateTimeOffset.UtcNow.AddDays(3);

        try
        {
            var oneA = await repository.Create("Ett bud A", endTime, seller.Id);
            var none = await repository.Create("Inga bud", endTime, seller.Id);
            var two = await repository.Create("Två bud", endTime, seller.Id);
            var oneB = await repository.Create("Ett bud B", endTime, seller.Id);
            await InsertBid(oneA.Id, buyer.Id, 100m);
            await InsertBid(two.Id, buyer.Id, 100m);
            await InsertBid(two.Id, buyer.Id, 200m);
            await InsertBid(oneB.Id, buyer.Id, 100m);

            // Act
            var auctions = await repository.GetAll(AuctionSort.Bids);

            // Assert: flest bud först, lika antal på id, inga bud sist
            var ids = auctions.Where(a => a.SellerId == seller.Id).Select(a => a.Id).ToList();
            Assert.Equal(new[] { two.Id, oneA.Id, oneB.Id, none.Id }, ids);
        }
        finally
        {
            await DeleteBidsAuctionsAndUsers(seller.Id, buyer.Id);
        }
    }
}
