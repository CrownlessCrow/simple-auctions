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

    [Fact]
    public async Task Create_SameEmailTwice_ThrowsDuplicateError()
    {
        // Arrange
        var repository = new UserRepository(CreateConfiguration());
        string email = $"{Guid.NewGuid()}@testmail.se";
        var user = await repository.Create(email, "hash1");

        try
        {
            // Act + Assert: andra gången ska databasen neka (felkod 1062 = dubblett)
            var exception = await Assert.ThrowsAsync<MySqlException>(
                () => repository.Create(email, "hash2"));
            Assert.Equal(1062, exception.Number);
        }
        finally
        {
            await DeleteTestUser(user.Id);
        }
    }

    [Fact]
    public async Task GetByEmail_UnknownEmail_ReturnsNull()
    {
        // Arrange
        var repository = new UserRepository(CreateConfiguration());
        string email = $"{Guid.NewGuid()}@testmail.se";   // unik, så den finns inte i databasen

        // Act
        var user = await repository.GetByEmail(email);

        // Assert
        Assert.Null(user);
    }

    [Fact]
    public async Task GetById_UnknownId_ReturnsNull()
    {
        // Arrange
        var repository = new UserRepository(CreateConfiguration());

        // Act
        var user = await repository.GetById(-1);   // ett negativt id kan aldrig finnas (AUTO_INCREMENT börjar på 1)

        // Assert
        Assert.Null(user);
    }

    [Fact]
    public async Task Create_Email254Characters_IsSavedAndReadBackUnchanged()
    {
        // Arrange: exakt 254 tecken, längsta tillåtna (kolumnen är VARCHAR(254))
        // 32 tecken unik del + 210 'a' + "@testmail.se" (12 tecken) = 254
        var repository = new UserRepository(CreateConfiguration());
        string email = Guid.NewGuid().ToString("N") + new string('a', 210) + "@testmail.se";
        Assert.Equal(254, email.Length);

        // Act
        var user = await repository.Create(email, "hash-som-testvärde");

        try
        {
            var savedUser = await repository.GetByEmail(email);

            // Assert: sparad och oförkortad
            Assert.NotNull(savedUser);
            Assert.Equal(email, savedUser.Email);
            Assert.Equal(254, savedUser.Email.Length);
        }
        finally
        {
            await DeleteTestUser(user.Id);
        }
    }

    [Fact]
    public async Task Create_Email255Characters_IsRejectedByDatabase()
    {
        // Arrange: 255 tecken, ett tecken för långt (kolumnen är VARCHAR(254))
        // 32 tecken unik del + 211 'a' + "@testmail.se" (12 tecken) = 255
        var repository = new UserRepository(CreateConfiguration());
        string email = Guid.NewGuid().ToString("N") + new string('a', 211) + "@testmail.se";
        Assert.Equal(255, email.Length);

        // Act + Assert: databasen ska neka (felkod 1406 = "Data too long")
        var exception = await Assert.ThrowsAsync<MySqlException>(
            () => repository.Create(email, "hash-som-testvärde"));
        Assert.Equal(1406, exception.Number);

        // Kontroll: ingen rad sparades, och ingen avkortad version heller
        var saved = await repository.GetByEmail(email);
        Assert.Null(saved);
    }
}