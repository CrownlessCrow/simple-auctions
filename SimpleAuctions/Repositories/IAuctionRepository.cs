using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Repositories;

public interface IAuctionRepository
{
    Task<List<Auction>> GetAll(AuctionSort sort = AuctionSort.Id, bool activeOnly = false, int? sellerId = null);
    Task<Auction?> GetById(int id);
    Task<Auction> Create(string name, DateTimeOffset endTime, int sellerId, decimal startPrice = 0, string? description = null, DateTimeOffset? startTime = null);
    Task<bool> Cancel(int id);
    Task<List<Auction>> GetByBidder(int buyerId);
}