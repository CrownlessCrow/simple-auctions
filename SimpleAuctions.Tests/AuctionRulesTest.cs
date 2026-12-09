namespace SimpleAuctions.Tests;

using Xunit;
using SimpleAuctions.Rules;

public class AuctionRulesTest
{
    // Fast "nu" så att testerna ger samma resultat varje gång
    private static readonly DateTimeOffset Now = new(2030, 1, 1, 12, 0, 0, TimeSpan.Zero); // år, månad, dag, timme, minut, sekund
    private static readonly DateTimeOffset Tomorrow = Now.AddDays(1);

    // Sluttid
[Theory]
[InlineData(0, "Namn måste finnas")]                              // tomt
[InlineData(201, "Namnet behöver vara mellan 1-200 karaktärer")]  // precis över max
public void Validate_ReturnsError_WhenNameLengthIsInvalid(int length, string expected)
{
    var result = AuctionRules.Validate(new string('a', length), Tomorrow, Now);
    Assert.Equal(expected, result);
}
    [Fact]
    public void Validate_ReturnsError_WhenNameIsNull()
    {
        var result = AuctionRules.Validate(null, Tomorrow, Now);
        Assert.NotNull(result);
    }
    
    [Fact]
    public void Validate_ReturnsNull_WhenName200WithSurroundingSpaces()
    {
        var name = "  " + new string('a', 200) + "  ";
        var result = AuctionRules.Validate(name, Tomorrow, Now);
        Assert.Null(result);
    }

    // Längd på auktionen: minst 1 dag, högst 1 månad (fynd 10 och 11)
    [Theory]
    [InlineData(1)]     // 1 sekund, fynd 10
    [InlineData(3600)]  // 1 timme
    [InlineData(86399)] // 1 dag minus 1 sekund, precis under gränsen
    public void Validate_ReturnsError_WhenAuctionIsShorterThanOneDay(int seconds)
    {
        var result = AuctionRules.Validate("Dator", Now.AddSeconds(seconds), Now);
        Assert.NotNull(result);
    }

    [Fact]
    public void Validate_ReturnsNull_WhenAuctionIsExactlyOneDay()
    {
        var result = AuctionRules.Validate("Dator", Now.AddDays(1), Now); // undre gränsen
        Assert.Null(result);
    }

    

    [Fact]
    public void Validate_ReturnsNull_WhenAuctionIsExactlyOneMonth()
    {
        var result = AuctionRules.Validate("Dator", Now.AddMonths(1), Now); // övre gränsen
        Assert.Null(result);
    }

    [Fact]
    public void Validate_ReturnsError_WhenAuctionIsOneMonthPlusOneSecond()
    {
        var result = AuctionRules.Validate("Dator", Now.AddMonths(1).AddSeconds(1), Now); // precis över gränsen
        Assert.NotNull(result);
    }

    // "1 månad" från 31 januari är 28 februari, eftersom .NET avrundar nedåt till sista dagen i månaden
[Fact]
public void Validate_ReturnsNull_WhenOneMonthFromJanuary31IsFebruary28()
{
    var now = new DateTimeOffset(2030, 1, 31, 12, 0, 0, TimeSpan.Zero);
    var endTime = new DateTimeOffset(2030, 2, 28, 12, 0, 0, TimeSpan.Zero);
    Assert.Null(AuctionRules.Validate("Dator", endTime, now));
}

[Fact]
public void Validate_ReturnsError_WhenOneSecondAfterFebruary28AndNowIsJanuary31()
{
    var now = new DateTimeOffset(2030, 1, 31, 12, 0, 0, TimeSpan.Zero);
    var endTime = new DateTimeOffset(2030, 2, 28, 12, 0, 1, TimeSpan.Zero);
    Assert.Equal("Auktionen får pågå i högst 1 månad", AuctionRules.Validate("Dator", endTime, now));
}

    [Fact]
    public void Validate_ReturnsError_WhenAuctionIs100Years()
    {
        var result = AuctionRules.Validate("Dator", Now.AddYears(100), Now); // fynd 11
        Assert.NotNull(result);
    }

    [Fact]
    public void Validate_ReturnsError_WhenEndTimeIsYear9999()
    {
        var endTime = new DateTimeOffset(9999, 12, 31, 23, 59, 59, TimeSpan.Zero); // fynd 11
        var result = AuctionRules.Validate("Dator", endTime, Now);
        Assert.NotNull(result);
    }

    [Fact]
    public void Validate_ReturnsError_WhenEndTimeYearIsBefore1000()
    {
        // "nu" sätts till år 500, annars nekas år 999 redan av framtidsregeln
        var now = new DateTimeOffset(500, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var endTime = new DateTimeOffset(999, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var result = AuctionRules.Validate("Dator", endTime, now);
        Assert.NotNull(result);
    }

    // Namn
    [Theory]
    [InlineData(0)]   // tomt
    [InlineData(201)] // precis över max
    public void Validate_ReturnsError_WhenNameLengthIsInvalid(int length)
    {
        var result = AuctionRules.Validate(new string('a', length), Tomorrow, Now);
        Assert.NotNull(result);
    }

    [Theory]
    [InlineData(1)]   // minsta giltiga
    [InlineData(199)] // precis under max
    [InlineData(200)] // största giltiga
    public void Validate_ReturnsNull_WhenNameLengthIsValid(int length)
    {
        var result = AuctionRules.Validate(new string('a', length), Tomorrow, Now);
        Assert.Null(result);
    }

    [Fact]
    public void Validate_ReturnsError_WhenNameIsOnlyWhitespace()
    {
        var result = AuctionRules.Validate("   ", Tomorrow, Now);
        Assert.NotNull(result);
    }
}
