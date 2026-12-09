using Microsoft.AspNetCore.Identity;
using NSubstitute;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using SimpleAuctions.Services;
using Xunit;

namespace SimpleAuctions.Tests;

public class UserServiceTest
{
    [Fact]
    public async Task Register_DoesNotSaveUser_WhenPasswordIsTooShort()
    {
        // Arrange
        var repository = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher<User>>();
        var service = new UserService(repository, hasher);

        // Act
        var result = await service.Register("luffy@onepiece.test", "1");

        // Assert
        Assert.NotNull(result.Error);
        await repository.DidNotReceive().Create(Arg.Any<string>(), Arg.Any<string>());
    }
}
