
namespace SimpleAuctions.Rules;

public static class BidRules
{
    // ta emot ett bud + högsta budet. (?) = highestBid kan vara null, eftersom första budet inte har något högsta bud att jämföra med
    public static string? Validate(
        decimal amount,
        decimal? highestBid = null,
        decimal? startingPrice = null,
        int? buyerId = null,
        int? sellerId = null,
        DateTime? endsAt = null,
        DateTime? now = null)

    {
        if (endsAt is not null) // auktionen slutar? ex, allt 18:00 over över.
        {
            var currentTime = now ?? DateTime.UtcNow; 
            if (currentTime >= endsAt.Value)
                return "Auction has already ended.";

        }



        {
            if (amount <= 0) // Regel 1: bud måste vara större än 0
                return "Amount must be greater than zero.";
            if (decimal.Round(amount, 2) != amount) // ändra det av avrudningen? t.ex 100.111 = 100.11 (Ja den ändras av avrundningen)
                return "Amount must have at most two decimal places."; // fel
            if (buyerId is not null && sellerId is not null && buyerId == sellerId) // R5 sääljarne får inte buda på sin egna auktion.
                return "Seller cannot bid on their own auction.";

            if (highestBid is null && startingPrice is not null && amount < startingPrice)//första budet måste minst start priset.
                return "Amount must be at least 1 higher than the current highest bid";

            if (highestBid is not null && amount < highestBid + 1)  // R4: finns det ett högsta bud och är nya budet lägre än högsta + 1 kr? Då nekas det. (+1 = minsta höjning, annars går det att höja med 1 öre)
                return "Amount must be at least 1 higher than the current highest bid";


            return null; // Om den inte ändras så är det OK
        }
    }
}


/*
//-------Orginal koden-------
namespace SimpleAuctions.Rules;

public static class BidRules
{
    public static string? Validate(decimal amount)
    {
        if (decimal.Round(amount, 2) != amount)
            return "Amount must have at most two decimal places.";
        return null;
    }
}
*/