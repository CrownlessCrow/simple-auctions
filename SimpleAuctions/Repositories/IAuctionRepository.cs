using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Repositories;

public interface IAuctionRepository
{
    Task<List<Auction>> GetAll(AuctionSort sort = AuctionSort.Id);
    Task<Auction?> GetById(int id);
    Task<Auction> Create(string name, DateTimeOffset endTime, int sellerId);
    Task<List<Auction>> GetByBidder(int buyerId);
}