using Microsoft.AspNetCore.Http;
using SimpleAuctions.DTOs;
using SimpleAuctions.Repositories;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Endpoints;

public static class BidEndpoints
{
    public static void MapBidEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auctions/{id:int}/bids");

        group.MapGet("", async (int id, AuctionRepository auctions, BidRepository bids) =>
        {
            if (await auctions.GetById(id) is null) return Results.NotFound();
            return Results.Ok(await bids.GetByAuction(id));
        });

        group.MapPost("", async (int id, CreateBidDto data, HttpContext context,
            BidRepository repository, AuctionRepository auctions, TimeProvider timeProvider) =>
        {
            int? buyerId = context.Session.GetInt32("UserId");
            if (buyerId is null) return Results.Unauthorized();

            var auction = await auctions.GetById(id);
            if (auction is null) return Results.NotFound();

            if (auction.SellerId == buyerId.Value)
                return Results.StatusCode(StatusCodes.Status403Forbidden);

            if (AuctionRules.IsEnded(auction.EndTime, timeProvider))
                return Results.Conflict(new { message = "The auction has ended." });

            var result = await repository.Create(id, data.Amount, buyerId.Value);
            if (!result.Found) return Results.NotFound();
            if (result.Error is not null) return Results.BadRequest(new { message = result.Error });

            return Results.Created($"/api/auctions/{id}/bids", result.Bid);
        }).WithMetadata(new RequiresLogin());
    }
}
