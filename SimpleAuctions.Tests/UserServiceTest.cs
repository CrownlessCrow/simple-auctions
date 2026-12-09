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

    [Fact]
    public async Task Register_SavesUserWithHashedPassword_WhenPasswordIsValid()
    {
        // Arrange
        var repository = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher<User>>();
        hasher.HashPassword(Arg.Any<User>(), "MonkeyD123").Returns("hashat-losenord");
        repository.Create("luffy@onepiece.test", "hashat-losenord")
            .Returns(Task.FromResult(new User(1, "luffy@onepiece.test", "hashat-losenord")));
        var service = new UserService(repository, hasher);

        // Act
        var result = await service.Register("luffy@onepiece.test", "MonkeyD123");

        // Assert
        Assert.Null(result.Error);
        Assert.Equal(1, result.User?.Id);
        await repository.Received(1).Create("luffy@onepiece.test", "hashat-losenord");
    }


}
