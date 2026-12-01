
namespace SimpleAuctions.Rules;

public static class BidRules
{
    // ta emot ett bud + högsta budet. (?) = highestBid kan vara null, eftersom första budet inte har något högsta bud att jämföra med
    public static string? Validate(decimal amount, decimal? highestBid = null, decimal? startPrice = null)
    {
        if (amount <= 0) // Regel 1: bud måste vara större än 0
            return "Beloppet måste vara större än noll.";
        if (decimal.Round(amount, 2) != amount) // ändra det av avrudningen? t.ex 100.111 = 100.11 (Ja den ändras av avrundningen)
            return "Beloppet får ha högst två decimaler."; // fel
        if (highestBid is null && startPrice is not null && amount < startPrice) // R3: första budet minst startpriset
             return "Beloppet måste vara minst startpriset.";

            

        if (highestBid is not null && amount < highestBid + 1)  // R4: finns det ett högsta bud och är nya budet lägre än högsta + 1 kr? Då nekas det. (+1 = minsta höjning, annars går det att höja med 1 öre)
            return "Beloppet måste vara minst 1 kr högre än det högsta budet.";


        return null; // Om den inte ändras så är det OK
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
            return "Beloppet får ha högst två decimaler.";
        return null;
    }
}
*/