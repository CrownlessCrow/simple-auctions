namespace SimpleAuctions.Tests;

using Xunit;
using SimpleAuctions.Rules;
using System.Runtime.CompilerServices;

public class UserRulesTest

{
    [Theory]
    [InlineData(0)]    // tomt
    [InlineData(1)]    // "1", säkerhetsfyndet
    [InlineData(7)]    // precis under gränsen
    [InlineData(129)]  // precis över max

    public void ValidatePassword_ReturnsError_WhenLengthIsInvalid(int length)

    {
        string password = new string('a', length);
        var result = UserRules.ValidatePassword(password);
        Assert.NotNull(result);

    }
    [Theory]
    [InlineData(8)]    // minsta giltiga
    [InlineData(20)]   // vanligt lösenord
    [InlineData(128)]  // största giltiga
    public void ValidatePassword_ReturnsNull_WhenLengthIsValid(int length)
    {
        string password = new string('a', length);
        var result = UserRules.ValidatePassword(password);
        Assert.Null(result);
    }
    [Fact]
    public void ValidatePassword_ReturnsError_WhenOnlyWhitespace()
    {
        var result = UserRules.ValidatePassword("        "); // 8 mellanslag
        Assert.NotNull(result);
    }
}