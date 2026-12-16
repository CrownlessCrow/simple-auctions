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
    [InlineData(0)]  // tid precis nu
    [InlineData(-1)] // 1 sekund sedan
    public void Validate_ReturnsError_WhenEndTimeIsNotInFuture(int seconds)
    {
        var result = AuctionRules.Validate("Dator", Now.AddSeconds(seconds), Now);
        Assert.Equal("Sluttiden måste ligga i framtiden", result);
    }

    [Fact]
    public void Validate_ReturnsError_WhenNameIsNull()
    {
        var result = AuctionRules.Validate(null, Tomorrow, Now);
        Assert.Equal("Namn måste finnas", result);
    }

    [Fact]
    public void Validate_ReturnsNull_WhenName200WithSurroundingSpaces()
    {
        var name = "  " + new string('a', 200) + "  ";
        var result = AuctionRules.Validate(name, Tomorrow, Now);
        Assert.Null(result);
    }

    // Längd på auktionen: minst 1 dag, högst 1 månad (C4a-3 och C4a-4)
    [Theory]
    [InlineData(1)]     // 1 sekund, C4a-3
    [InlineData(3600)]  // 1 timme
    [InlineData(86399)] // 1 dag minus 1 sekund, precis under gränsen
    public void Validate_ReturnsError_WhenAuctionIsShorterThanOneDay(int seconds)
    {
        var result = AuctionRules.Validate("Dator", Now.AddSeconds(seconds), Now);
        Assert.Equal("Auktionen måste pågå i minst 1 dag", result);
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
        Assert.Equal("Auktionen får pågå i högst 1 månad", result);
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
        var result = AuctionRules.Validate("Dator", Now.AddYears(100), Now); // C4a-4
        Assert.Equal("Auktionen får pågå i högst 1 månad", result);
    }

    [Fact]
    public void Validate_ReturnsError_WhenEndTimeIsYear9999()
    {
        var endTime = new DateTimeOffset(9999, 12, 31, 23, 59, 59, TimeSpan.Zero); // C4a-4
        var result = AuctionRules.Validate("Dator", endTime, Now);
        Assert.Equal("Auktionen får pågå i högst 1 månad", result);
    }

    [Fact]
    public void Validate_ReturnsError_WhenEndTimeYearIsBefore1000()
    {
        // "nu" sätts till år 500, så att sluttiden ligger i framtiden och bara årsregeln kan neka
        var now = new DateTimeOffset(500, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var endTime = new DateTimeOffset(999, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var result = AuctionRules.Validate("Dator", endTime, now);
        Assert.Equal("Sluttiden behöver vara år 1000 eller senare.", result);
    }

    // Namn
    [Theory]
    [InlineData(0, "Namn måste finnas")]                              // tomt
    [InlineData(201, "Namnet behöver vara mellan 1-200 karaktärer")]  // precis över max
    public void Validate_ReturnsError_WhenNameLengthIsInvalid(int length, string expected)
    {
        var result = AuctionRules.Validate(new string('a', length), Tomorrow, Now);
        Assert.Equal(expected, result);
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
        Assert.Equal("Namn måste finnas", result);
    }

    // Sortering av listan (regel L6, L7 och L8)
    [Theory]
    [InlineData("name", AuctionSort.Name)]
    [InlineData("Name", AuctionSort.Name)]       // L6
    [InlineData("NAME", AuctionSort.Name)]       // L6
    [InlineData("endTime", AuctionSort.EndTime)]
    [InlineData("endtime", AuctionSort.EndTime)] // L6
    [InlineData("ENDTIME", AuctionSort.EndTime)] // L6
    [InlineData("price", AuctionSort.Price)]     // L12
    [InlineData("Price", AuctionSort.Price)]     // L12, jfr L6
    [InlineData("PRICE", AuctionSort.Price)]     // L12, jfr L6
    [InlineData("bids", AuctionSort.Bids)]       // L13
    [InlineData("Bids", AuctionSort.Bids)]       // L13, jfr L6
    [InlineData("BIDS", AuctionSort.Bids)]       // L13, jfr L6
    [InlineData("", AuctionSort.Id)]             // L8, ?sort=
    [InlineData(null, AuctionSort.Id)]           // L8, ingen sort alls
    public void TryParseSort_ReturnsTrue_WhenSortIsAllowed(string? sort, AuctionSort expected)
    {
        var ok = AuctionRules.TryParseSort(sort, out var result);
        Assert.True(ok);
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("hack")]
    [InlineData("end_time")]                     // databasens kolumnnamn, C7-13
    [InlineData("id")]
    [InlineData(" name")]                        // mellanslag före
    [InlineData("name;DROP TABLE auctions")]     // SQL-injektion, C7-16
    public void TryParseSort_ReturnsFalse_WhenSortIsUnknown(string sort)
    {
        var ok = AuctionRules.TryParseSort(sort, out _);
        Assert.False(ok); // L7, endpointen svarar 400
    }

    // Filter på säljare (regel L10 och L11)
    [Theory]
    [InlineData("me", true)]                     // L10
    [InlineData("Me", true)]                     // L11, jfr L6
    [InlineData("ME", true)]                     // L11, jfr L6
    [InlineData("", false)]                      // L11, jfr L8, ?seller=
    [InlineData(null, false)]                    // L11, jfr L8, ingen seller alls
    public void TryParseSeller_ReturnsTrue_WhenSellerIsAllowed(string? seller, bool expectedOnlyMine)
    {
        var ok = AuctionRules.TryParseSeller(seller, out var onlyMine);
        Assert.True(ok);
        Assert.Equal(expectedOnlyMine, onlyMine);
    }

    [Theory]
    [InlineData("hack")]                         // L11, jfr L7
    [InlineData("5")]                            // L11, ?seller=5
    [InlineData(" me")]                          // L11, mellanslag före
    [InlineData("me;DROP TABLE auctions")]       // L11, SQL-injektion, jfr L7
    public void TryParseSeller_ReturnsFalse_WhenSellerIsUnknown(string seller)
    {
        var ok = AuctionRules.TryParseSeller(seller, out _);
        Assert.False(ok); // L11, endpointen svarar 400
    }

    // L2: ?status=active – tomt betyder alla, okänt värde ger fel
    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("active", true)]
    [InlineData("Active", true)]
    public void TryParseStatus_ReturnsTrue_WhenStatusIsAllowed(string? status, bool expectedActiveOnly)
    {
        bool ok = AuctionRules.TryParseStatus(status, out bool activeOnly);
        Assert.True(ok);
        Assert.Equal(expectedActiveOnly, activeOnly);
    }

    [Theory]
    [InlineData("ended")]
    [InlineData("hack")]
    public void TryParseStatus_ReturnsFalse_WhenStatusIsUnknown(string status)
    {
        Assert.False(AuctionRules.TryParseStatus(status, out _));
    }

    // Starttid (regel S1 och S2)
    [Fact]
    public void ValidateStartTime_StartAfterEnd_ReturnsError()
    {
        // Arrange (regel S2)
        var end = DateTimeOffset.UtcNow.AddDays(2);
        var start = end.AddHours(1);

        // Act
        string? error = AuctionRules.ValidateStartTime(start, end);

        // Assert
        Assert.Equal("Starttiden måste vara före sluttiden.", error);
    }

    [Fact]
    public void ValidateStartTime_NoStartTime_ReturnsNull()
    {
        // Arrange (regel S1)
        var end = DateTimeOffset.UtcNow.AddDays(2);

        // Act
        string? error = AuctionRules.ValidateStartTime(null, end);

        // Assert
        Assert.Null(error);
    }

    [Fact]
    public void ValidateStartTime_StartEqualsEnd_ReturnsError()
    {
        // Gränsen i S2: exakt samma tid nekas
        string? error = AuctionRules.ValidateStartTime(Tomorrow, Tomorrow);

        Assert.Equal("Starttiden måste vara före sluttiden.", error);
    }

    [Fact]
    public void ValidateStartTime_OneSecondBeforeEnd_ReturnsNull()
    {
        // Gränsen i S2: 1 sekund före sluttiden godkänns
        string? error = AuctionRules.ValidateStartTime(Tomorrow.AddSeconds(-1), Tomorrow);

        Assert.Null(error);
    }
}
