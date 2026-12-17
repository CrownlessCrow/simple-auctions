using SimpleAuctions.DTOs;
using SimpleAuctions.Repositories;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Endpoints;

public static class AuctionEndpoints
{
    public static void MapAuctionEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auctions");
        group.MapGet("", async (HttpContext context, IAuctionRepository repository) =>
        {
            // Läser sort direkt från query, så att två sort-värden kan upptäckas (regel L7)
            var sortValues = context.Request.Query["sort"];
            if (sortValues.Count > 1 || !AuctionRules.TryParseSort(sortValues.FirstOrDefault(), out var sort))
                return Results.BadRequest(new { message = "Okänt sorteringsvärde. Tillåtna värden: name, endTime, price, bids." });

            // L2: ?status=active, okänt värde ger 400
            var statusValues = context.Request.Query["status"];
            if (statusValues.Count > 1 || !AuctionRules.TryParseStatus(statusValues.FirstOrDefault(), out bool activeOnly))
                return Results.BadRequest(new { message = "Okänt värde för status. Tillåtet värde: active." });

            // L10 och L11: ?seller=me visar bara den inloggades auktioner
            var sellerValues = context.Request.Query["seller"];
            if (sellerValues.Count > 1 || !AuctionRules.TryParseSeller(sellerValues.FirstOrDefault(), out bool onlyMine))
                return Results.BadRequest(new { message = "Okänt värde för seller. Tillåtet värde: me." });

            int? userId = context.Session.GetInt32("UserId");
            if (onlyMine && userId is null)
                return Results.Json(new { message = "Du behöver vara inloggad." }, statusCode: 401);

            return Results.Ok(await repository.GetAll(sort, activeOnly, onlyMine ? userId : null));
        });
        group.MapGet("/{id:int}", async (int id, IAuctionRepository auctions, BidRepository bids) =>
        {
            var auction = await auctions.GetById(id);
            if (auction is null) return Results.NotFound();
            var history = await bids.GetByAuction(id);
            var now = DateTimeOffset.UtcNow;
            bool ended = now >= auction.EndTime;
            bool started = auction.StartTime is null || now >= auction.StartTime; // S5, utan starttid har auktionen startat (S1)
            var highest = history.FirstOrDefault();
            return Results.Ok(new
            {
                auction.Id,
                auction.Name,
                auction.EndTime,
                auction.SellerId,
                auction.Cancelled,
                auction.StartPrice,
                auction.Description,
                auction.StartTime,
                started,
                ended,
                currentPrice = highest?.Amount,
                winnerId = ended && !auction.Cancelled ? highest?.BuyerId : null,
                bids = history
            });
        });
        group.MapPost("", async (CreateAuctionDto data, HttpContext context, IAuctionRepository repository) =>
        {
            int? sellerId = context.Session.GetInt32("UserId");
            if (sellerId is null) return Results.Json(new { message = "Du behöver vara inloggad." }, statusCode: 401);
            if (string.IsNullOrWhiteSpace(data.Name) || data.Name.Trim().Length > 200
                || data.EndTime <= DateTimeOffset.UtcNow || data.EndTime.Year < 1000)
                return Results.BadRequest(new { message = "Namn (1–200 tecken) och en sluttid i framtiden krävs." });
            if (data.StartPrice < 0 || decimal.Round(data.StartPrice, 2) != data.StartPrice) // R3: startpriset måste vara giltigt
                return Results.BadRequest(new { message = "Startpriset får inte vara negativt och får ha högst två decimaler." });
            if (data.Description is not null && data.Description.Trim().Length > 1000) // A6: beskrivning högst 1000 tecken
                return Results.BadRequest(new { message = "Beskrivningen får vara högst 1000 tecken." });
            string? startTimeError = AuctionRules.ValidateStartTime(data.StartTime, data.EndTime); // S1 och S2
            if (startTimeError is not null)
                return Results.BadRequest(new { message = startTimeError });
            string? description = string.IsNullOrWhiteSpace(data.Description) ? null : data.Description.Trim(); // A6: bara mellanslag = ingen beskrivning
            var auction = await repository.Create(data.Name.Trim(), data.EndTime, sellerId.Value, data.StartPrice, description, data.StartTime);
            return Results.Created($"/api/auctions/{auction.Id}", auction);
        });
        group.MapPost("/{id:int}/cancel", async (int id, HttpContext context, IAuctionRepository auctions, IUserRepository users) =>
            {
                int? userId = context.Session.GetInt32("UserId");
                if (userId is null)
                    return Results.Json(new { message = "Du behöver vara inloggad." }, statusCode: StatusCodes.Status401Unauthorized);

                var user = await users.GetById(userId.Value);
                if (user is null)
                    return Results.Json(new { message = "Du behöver vara inloggad." }, statusCode: StatusCodes.Status401Unauthorized);

                var auction = await auctions.GetById(id);
                if (auction is null)
                    return Results.NotFound(new { message = "Auktionen hittades inte." });

                string? error = AdminRules.Validate(user, auction, DateTimeOffset.UtcNow);
                if (error is not null)
                {
                    if (!user.IsAdmin)
                        return Results.Json(new { message = error }, statusCode: StatusCodes.Status403Forbidden);
                    return Results.BadRequest(new { message = error });
                }

                await auctions.Cancel(id);
                return Results.Ok(new { message = "Auktionen är avbruten." });
            });

        // Auktioner man har budat på, även avslutade. Kräver inloggning.
        group.MapGet("/bidded", async (HttpContext context, IAuctionRepository repository) =>
        {
            int? userId = context.Session.GetInt32("UserId");
            if (userId is null)
                return Results.Json(new { message = "Du behöver vara inloggad." }, statusCode: 401);

            return Results.Ok(await repository.GetByBidder(userId.Value));
        });
    }
}