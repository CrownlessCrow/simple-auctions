namespace SimpleAuctions.Tests;

using Xunit;
using SimpleAuctions.Rules;

public class BidRulesTest
{
    [Fact] // Testa medoden om den funkar
    public void Validate_TwoDecimals_IsOk()
    {
        var result = BidRules.Validate(150.50m);   // gör, resultat lådan innehåll (null eller inte)

        Assert.Null(result);                       // kontrollera: null betyder "inget fel"
    }

    // R1: Ekvivalensklass "ogiltigt" + gränsvärdet 0
    [Theory] // Testfiler, då jag testa 0, -0.01 och -100. Förväntad resultat Grönt
    [InlineData(0)]
    [InlineData(-0.01)]
    [InlineData(-100)]
    public void Validate_ReturnsError_WhenAmountIsZeroOrNegative(double amount)
    {
        var result = BidRules.Validate((decimal)amount);

        Assert.NotNull(result); // Null = Rött
    }

    // Testa gilltiga tal. Förväntat resultat Grönt
    [Theory]
    [InlineData(0.01)]
    [InlineData(100)]
    public void Validate_ReturnsNull_WhenAmountIsPositive(double amount)
    {
        var result = BidRules.Validate((decimal)amount);

        Assert.Null(result);
    }

// R3: Ekvivalensklass "ogiltigt" - första budet lägre än startpriset
    [Theory]
    [InlineData(99.99, 100)] // startpris - 0,01 (gränsvärde, nekas)
    [InlineData(50, 100)]    // klart under startpris
    public void Validate_ReturnsError_WhenFirstBidIsBelowStartingPrice(double amount, double startingPrice)
    {
        var result = BidRules.Validate((decimal)amount, highestBid: null, startingPrice: (decimal)startingPrice);
        Assert.NotNull(result);
    }

    // R3: Ekvivalensklass "giltigt" - första budet minst startpriset
    [Theory]
    [InlineData(100, 100)]   // exakt startpris (gränsvärde, godkänns)
    [InlineData(150, 100)]   // över startpris
    public void Validate_ReturnsNull_WhenFirstBidMeetsStartingPrice(double amount, double startingPrice)
    {
        var result = BidRules.Validate((decimal)amount, highestBid: null, startingPrice: (decimal)startingPrice);
        Assert.Null(result);
    }




    // R4: Ekvivalensklass "ogiltigt" + gränsvärden (lika högt, under 1 kr högre)
    [Theory]
    [InlineData(100, 100)]    // lika högt som högsta budet (TF5)
    [InlineData(90, 100)]     // lägre än högsta budet (TF6)
    [InlineData(100.99, 100)] // högre, men inte 1 kr högre
    public void Validate_ReturnsError_WhenBidIsNotOneKrHigher(double amount, double highestBid)
    {
        var result = BidRules.Validate((decimal)amount, (decimal)highestBid);
        Assert.NotNull(result);
    }



    // R4: Ekvivalensklass "giltigt" + minsta giltiga värdet
    [Theory]
    [InlineData(101, 100)]    // exakt 1 kr högre (gränsen)
    [InlineData(150, 100)]    // klart högre
    public void Validate_ReturnsNull_WhenBidIsOneKrHigher(double amount, double highestBid)
    {
        var result = BidRules.Validate((decimal)amount, (decimal)highestBid);
        Assert.Null(result);
    }
[Fact]
public void Validate_ReturnError_WhenBuyerIsSeller()
    {
        var result = BidRules.Validate(150m, buyerId: 1, sellerId: 1);
        Assert.NotNull(result);
    }

[Fact]
public void Validate_ReturnsNull_WhenBuyerIsNotSeller()
    {
        var result = BidRules.Validate(150m, buyerId: 2, sellerId: 1);
        Assert.Null(result);
    }


[Theory]
[InlineData(-1, true)]
[InlineData(0, false)]
[InlineData(1, false)]
public void Validate_EndTimeBoundary_ReturnsExpected(int secondsOffset, bool expectedValid)

{
    var endsAt= new DateTime(2026, 12, 10, 18, 0, 0, DateTimeKind.Utc);
    var now = endsAt.AddSeconds(secondsOffset);

    var result = BidRules.Validate(200m, 100m, null, 2, 1, endsAt, now);

Assert.Equal(expectedValid, result == null);


}
}