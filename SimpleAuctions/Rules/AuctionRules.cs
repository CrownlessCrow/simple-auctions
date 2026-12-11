namespace SimpleAuctions.Rules;

public static class AuctionRules
{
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
}
