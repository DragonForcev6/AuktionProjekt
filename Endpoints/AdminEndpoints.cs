using Microsoft.AspNetCore.Http;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.Endpoints;

public static class AdminEndpoints
{
    public static void MapAdminEndpoints(this WebApplication app)
    {
        app.MapGet("/api/admin", async (
            HttpContext context,
            UserRepository repository) =>
        {
            var userId = context.Session.GetInt32("UserId");

            if (userId is null)
                return Results.Unauthorized();

            var user = await repository.GetById(userId.Value);

            if (user is null)
                return Results.Unauthorized();

            if (!user.IsAdmin)
                return Results.StatusCode(StatusCodes.Status403Forbidden);

            return Results.Ok(new
            {
                message = "Admin åtkomst verifierad",
                user.Id,
                user.Username,
                user.Email,
                user.IsAdmin
            });
        });
    app.MapDelete("/api/admin/auctions/{id:int}", async(
        int id,
        HttpContext context,
        UserRepository users,
        AuctionRepository auctions) =>
    {
        var userId = context.Session.GetInt32("UserId");
        if (userId is null)
            return Results.Unauthorized();

        var user = await users.GetById(userId.Value);
        if (user is null)
            return Results.Unauthorized();

        if (!user.IsAdmin)
            return Results.StatusCode(StatusCodes.Status403Forbidden);

        var deleted = await auctions.DeleteWithBids(id);
        return deleted ? Results.NoContent() : Results.NotFound();
    });
    }
}
