using System.Net.Mail;
using Microsoft.AspNetCore.Identity;
using MySqlConnector;
using SimpleAuctions.DTOs;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;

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
           if (email.Length > 254)
{
    return Results.BadRequest(new
    {
        message = "Email must not exceed 254 characters."
    });
}

if (!MailAddress.TryCreate(email, out var address))
{
    return Results.BadRequest(new
    {
        message = "Invalid email format."
    });
}

if (address.Address != email)
{
    return Results.BadRequest(new
    {
        message = "Email format is invalid."
    });
}

if (string.IsNullOrWhiteSpace(data.Password))
{
    return Results.BadRequest(new
    {
        message = "Password is required."
    });
}

if (data.Password.Length > 128)
{
    return Results.BadRequest(new
    {
        message = "Password must not exceed 128 characters."
    });
}
                
                if (username.Length is 0 or > 50 || username.Any(char.IsWhiteSpace))
             {
                return Results.BadRequest(new
                    {
                        message = "Username must be between 1 and 50 characters and contain no spaces."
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
                return Results.Created($"/api/users/{user.Id}", new UserResponseDto(user.Id, user.Email));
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