namespace SimpleAuctions.Rules;

// Hur listan med auktioner sorteras (regel L5–L9)
public enum AuctionSort
{
    Id,
    Name,
    EndTime,
    Price,
    Bids
}

public static class AuctionRules
{
    // Tolkar ?sort= (regel L6, L7 och L8).
    // Tomt eller saknat värde ger id-ordning (L8).
    // Stora och små bokstäver spelar ingen roll (L6).
    // Alla andra värden är ogiltiga och ger false (L7).
    public static bool TryParseSort(string? sort, out AuctionSort result)
    {
        result = AuctionSort.Id;

        if (string.IsNullOrEmpty(sort))
            return true;

        if (sort.Equals("name", StringComparison.OrdinalIgnoreCase))
        {
            result = AuctionSort.Name;
            return true;
        }

        if (sort.Equals("endTime", StringComparison.OrdinalIgnoreCase))
        {
            result = AuctionSort.EndTime;
            return true;
        }

        if (sort.Equals("price", StringComparison.OrdinalIgnoreCase)) // L12
        {
            result = AuctionSort.Price;
            return true;
        }
        
        if (sort.Equals("bids", StringComparison.OrdinalIgnoreCase)) // L13
        {
            result = AuctionSort.Bids;
            return true;
        }

        return false;
    }

    // L10 och L11: ?seller=me visar bara den inloggades auktioner. Tomt eller saknat = alla.
    public static bool TryParseSeller(string? seller, out bool onlyMine)
    {
        onlyMine = false;

        if (string.IsNullOrEmpty(seller))
            return true;

        if (seller.Equals("me", StringComparison.OrdinalIgnoreCase))
        {
            onlyMine = true;
            return true;
        }

        return false;
    }

    // L2: ?status=active visar bara auktioner med sluttid efter nu. Tomt eller saknat = alla.
    public static bool TryParseStatus(string? status, out bool activeOnly)
    {
        activeOnly = false;

        if (string.IsNullOrEmpty(status))
            return true;

        if (status.Equals("active", StringComparison.OrdinalIgnoreCase))
        {
            activeOnly = true;
            return true;
        }

        return false;
    }

    public static string? Validate(string? name, DateTimeOffset endTime, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "Namn måste finnas";
        if (name.Trim().Length > 200)
            return "Namnet behöver vara mellan 1-200 karaktärer";
        if (endTime.Year < 1000) // före framtidsregeln, annars nås den aldrig
            return "Sluttiden behöver vara år 1000 eller senare.";
        if (endTime <= now)
            return "Sluttiden måste ligga i framtiden";
        if (endTime < now.AddDays(1)) // minst 1 dag
            return "Auktionen måste pågå i minst 1 dag";
        if (endTime > now.AddMonths(1)) // högst 1 månad
            return "Auktionen får pågå i högst 1 månad";

        return null; // OK
    }

    // S1: ingen starttid betyder att auktionen startar direkt.
    // S2: starttiden måste ligga före sluttiden.
    public static string? ValidateStartTime(DateTimeOffset? startTime, DateTimeOffset endTime)
    {
        if (startTime is null)
            return null;
        if (startTime >= endTime)
            return "Starttiden måste vara före sluttiden.";
        return null;
    }
}
