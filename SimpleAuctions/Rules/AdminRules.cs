using SimpleAuctions.Models;

namespace SimpleAuctions.Rules;

public static class AdminRules
{
    public static string? Validate(User user, Auction auction, DateTimeOffset now)
{
    if (!user.IsAdmin)
    return "Only admins can cancel auctions.";

    if (auction.Cancelled)
    return "Auction is already cancelled.";

    return null;

}
}