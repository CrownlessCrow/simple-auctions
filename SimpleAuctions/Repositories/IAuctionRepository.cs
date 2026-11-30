using SimppleAuctions.Models;

namespace SimpleAuctions.Repositories;

public interface IAuctionRepository
{
    Auction? GetById(int id);
}