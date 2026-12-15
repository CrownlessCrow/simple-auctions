using SimpleAuctions.Models;

namespace SimpleAuctions.Rules;

public static class AdminRules
{
    public static string? Validate(User user, Auction auction, DateTimeOffset now)
    {
        if (!user.IsAdmin)
            return "Bara admin kan avbryta auktioner.";

        if (auction.Cancelled)
            return "Auktionen är redan avbruten.";

        if (auction.EndTime <= now)
            return "En avslutad auktion kan inte avbrytas.";

        return null;
    }
}