using Microsoft.Extensions.Configuration;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.Tests;

public class AuctionRepositoryTest
{
    private static AuctionRepository CreateRepository()
    {
        var connectionString = Environment.GetEnvironmentVariable("TEST_AUCTION_DB")
            ?? throw new InvalidOperationException("Missing TEST_AUCTION_DB.");

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:AuctionDatabase"] = connectionString
            })
            .Build();

        return new AuctionRepository(configuration);
    }

    [Fact]
    public async Task GetById_UnknownId_ReturnsNull()
    {
        var repository = CreateRepository();

        var auction = await repository.GetById(-1);

        Assert.Null(auction);
    }
}