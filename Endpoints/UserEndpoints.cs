
using Microsoft.AspNetCore.Identity;
using MySqlConnector;
using SimpleAuctions.DTOs;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Endpoints;

public static class UserEndpoints
{
    public static void MapUserEndpoints(this WebApplication app)
             {
        app.MapPost("/api/users", async (
        CreateUserDto data,
        UserRepository repository,
        IPasswordHasher<User> hasher) =>
        {
            string username = data.Username?.Trim() ?? "";
            string email = data.Email?.Trim().ToLowerInvariant() ?? "";
            string? validationError =
            UserRegistrationRules.Validate(username, email, data.Password);

                    if (validationError is not null)
            {
                    return Results.BadRequest(new
{
                    message = validationError
});
            }
                
        
                var user = new User(0, email, "", username, false);
                string hash = hasher.HashPassword(user,data.Password);
            try
            {
                user = await repository.Create(
                 username,
                 email,
                  hash);
                return Results.Created($"/api/users/{user.Id}", new UserResponseDto(user.Id, user.Email, user.IsAdmin));
            }
            catch (MySqlException ex) when (ex.Number == 1062)
            {
            return Results.Conflict(new
        {
        message = "Email or username is already registered."
        });
            }

            
});
        // Endast egen användare; inga lösenordshashar i API-svaren.
        app.MapGet("/api/users/{id:int}", async (
    int id,
    HttpContext context,
    UserRepository repository) =>
{
    int? userId = context.Session.GetInt32("UserId");

    if (userId is null)
        return Results.Unauthorized();

    if (id != userId)
        return Results.StatusCode(403);

    var user = await repository.GetById(id);

    return user is null
        ? Results.NotFound()
        : Results.Ok(new
        {
            user.Id,
            user.Username,
            user.Email,
            user.IsAdmin
        });
    });
    }
}