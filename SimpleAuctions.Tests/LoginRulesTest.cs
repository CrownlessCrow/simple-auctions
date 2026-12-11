namespace SimpleAuctions.Tests;

using Xunit;
using SimpleAuctions.Rules;

public class LoginRulesTest
{
    [Theory]
    [InlineData(0)]   // inga fel försök
    [InlineData(4)]   // precis under gränsen
    public void IsBlocked_ReturnsFalse_WhenFewerThanFiveFailedAttempts(int failedAttempts)
    {
        Assert.False(LoginRules.IsBlocked(failedAttempts));
    }

    [Theory]
    [InlineData(5)]   // gränsen
    [InlineData(6)]   // över gränsen
    public void IsBlocked_ReturnsTrue_WhenFiveOrMoreFailedAttempts(int failedAttempts)
    {
        Assert.True(LoginRules.IsBlocked(failedAttempts));
    }
}