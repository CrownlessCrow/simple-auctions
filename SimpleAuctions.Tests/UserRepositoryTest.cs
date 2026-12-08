namespace SimpleAuctions.Tests;

using Microsoft.Extensions.Configuration;
using MySqlConnector;
using SimpleAuctions.Repositories;
using Xunit;
public class UserRepositoryTest
{
    // Läser anslutningen från miljövariabeln TEST_AUCTION_DB
    private static IConfigurationRoot CreateConfiguration()
    {
        var connectionString = Environment.GetEnvironmentVariable("TEST_AUCTION_DB")
            ?? throw new InvalidOperationException("Missing TEST_AUCTION_DB");
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
        {
        ["ConnectionStrings:AuctionDatabase"] = connectionString
        })
        .Build();
    }
    
    // Tar bort en testanvändare, så att databasen blir som förut
    private static async Task DeleteTestUser(int userId)
    {
        var connectionString = CreateConfiguration().GetConnectionString("AuctionDatabase");
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();

        await using var command = new MySqlCommand(
            "DELETE FROM users WHERE id = @id;", connection);
        command.Parameters.AddWithValue("@id", userId);
        await command.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task Create_NewUser_UserCanBeReadBack()
    {
        // Arrange
        var repository = new UserRepository(CreateConfiguration());
        string email = $"{Guid.NewGuid()}@testmail.se";   // unik varje gång

        // Act
        var user = await repository.Create(email, "hash-som-testvärde");

        try
        {
            var savedUser = await repository.GetByEmail(email);

            // Assert
            Assert.NotNull(savedUser);
            Assert.Equal(user.Id, savedUser.Id);
            Assert.Equal(email, savedUser.Email);
        }
        finally
        {
            await DeleteTestUser(user.Id);
        }
    }

}