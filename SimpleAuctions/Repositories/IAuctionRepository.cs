using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Repositories;

public interface IAuctionRepository
{
    Task<List<Auction>> GetAll(AuctionSort sort = AuctionSort.Id, bool activeOnly = false);
    Task<Auction?> GetById(int id);
    Task<Auction> Create(string name, DateTimeOffset endTime, int sellerId, decimal startPrice = 0);
    Task<bool> Cancel(int id);
}