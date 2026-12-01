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

    // R3: första budet måste vara minst startpriset (ogiltig klass + gränsvärde)
    [Theory]
    [InlineData(99.99, 100)]  // precis under startpriset
    [InlineData(50, 100)]     // klart under startpriset
    public void Validate_ReturnsError_WhenFirstBidIsBelowStartPrice(double amount, double startPrice)
    {
        var result = BidRules.Validate((decimal)amount, null, (decimal)startPrice);
        Assert.NotNull(result);
    }

    // R3: första budet (giltig klass + gränsvärde)
    [Theory]
    [InlineData(100, 100)]    // exakt startpriset (gränsen)
    [InlineData(150, 100)]    // över startpriset
    public void Validate_ReturnsNull_WhenFirstBidIsAtLeastStartPrice(double amount, double startPrice)
    {
        var result = BidRules.Validate((decimal)amount, null, (decimal)startPrice);
        Assert.Null(result);
    }
    
    [Fact]
    public void IsOwnAuction_ReturnsTrue_WhenBuyerIsSeller()
    {
        var result = BidRules.IsOwnAuction(3, 3);
        Assert.True(result);
    }

    [Fact]
    public void IsOwnAuction_ReturnFalse_WhenBuyerIsNotSeller()
    {
        var result = BidRules.IsOwnAuction(3, 5);
        Assert.False(result);
    }



}