namespace SimpleAuctions.Models;

public record Auction(int Id, string Name, DateTimeOffset EndTime, int SellerId, bool Cancelled = false, decimal StartPrice = 0, DateTimeOffset? StartTime = null);