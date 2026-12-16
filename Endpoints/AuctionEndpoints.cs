using SimpleAuctions.DTOs;
using SimpleAuctions.Repositories;
using SimpleAuctions.Rules;
namespace SimpleAuctions.Endpoints;

public static class AuctionEndpoints
{
    public static void MapAuctionEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auctions");
        group.MapGet("", async (
    bool? includeEnded,
    string? sortBy,
    string? sortOrder,
    AuctionRepository repository,
    TimeProvider timeProvider) =>
{
    string selectedSort = (sortBy ?? "ending").ToLowerInvariant();
    string selectedOrder = (sortOrder ?? "asc").ToLowerInvariant();

    if (selectedSort is not ("ending" or "name" or "currentbid" or "bidcount" or "seller"))
        return Results.BadRequest(new { message = "Invalid sortBy value." });

    if (selectedOrder is not ("asc" or "desc"))
        return Results.BadRequest(new { message = "sortOrder must be 'asc' or 'desc'." });

    var auctions = await repository.GetAll(
        includeEnded ?? false,
        selectedSort,
        selectedOrder,
        timeProvider.GetUtcNow());

    return Results.Ok(auctions);
});
        group.MapGet("/{id:int}", async (
    int id,
    AuctionRepository auctions,
    BidRepository bids,
    UserRepository users,
    TimeProvider timeProvider) =>
{
    var auction = await auctions.GetById(id);
    if (auction is null) return Results.NotFound();

    var history = await bids.GetByAuction(id);
    bool ended = AuctionRules.IsEnded(auction.EndTime, timeProvider);
    var highest = history.FirstOrDefault();

    var winner = ended && highest is not null
        ? await users.GetById(highest.BuyerId)
        : null;

    return Results.Ok(new
    {
        auction.Id,
        auction.Name,
        auction.EndTime,
        auction.SellerId,
        ended,
        currentPrice = highest?.Amount,
        winner = winner is null
            ? null
            : new { winner.Id, winner.Username },
        bids = history
    });
}   );
        group.MapPost("", async (CreateAuctionDto data, HttpContext context, AuctionRepository repository) =>
        {
            int? sellerId = context.Session.GetInt32("UserId");
            if (sellerId is null) return Results.Unauthorized();
            if (string.IsNullOrWhiteSpace(data.Name) || data.Name.Trim().Length > 200
                || data.EndTime <= DateTimeOffset.UtcNow || data.EndTime.Year < 1000)
                return Results.BadRequest(new { message = "Name (1–200 characters) and a future endTime are required." });
            var auction = await repository.Create(data.Name.Trim(), data.EndTime, sellerId.Value);
            return Results.Created($"/api/auctions/{auction.Id}", auction);
        }).WithMetadata(new RequiresLogin());
    }
}
