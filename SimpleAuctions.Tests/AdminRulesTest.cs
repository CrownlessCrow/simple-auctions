using System.Diagnostics.CodeAnalysis;
using Microsoft.VisualBasic;
using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Tests;

public class AdminRulesTest
{
    [Fact]
    public void Validate_ReturnsError_WhenUserIsNotAdmin()
    {
        var user = new User(1, "luffy@onepiece.test", "hash", IsAdmin: false);
        var now = DateTimeOffset.UtcNow;
        var auction = new Auction(1, "Straw Hat", now.AddDays(1), SellerId: 1);

        var error = AdminRules.Validate(user, auction, now);

        Assert.Equal("Only admins can cancel auctions.", error);
    }

    [Fact]
    public void Validate_ReturnsError_WhenAuctionIsAlreadyCancelled()
    {
        var admin = new User(2, "admin@onepiece.test", "hash", IsAdmin: true);
        var now = DateTimeOffset.UtcNow;
        var auction = new Auction(1, "Straw Hat", now.AddDays(1), SellerId: 1, Cancelled: true);

        var error = AdminRules.Validate(admin, auction, now);

        Assert.Equal("Auction is already cancelled.", error);
    }
}
