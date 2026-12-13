using Microsoft.Extensions.Configuration;
using SimpleAuctions.Repositories;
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
}