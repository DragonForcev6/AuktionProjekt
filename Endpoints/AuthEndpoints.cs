using Microsoft.AspNetCore.Identity;
using SimpleAuctions.DTOs;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using SimpleAuctions.Services;

namespace SimpleAuctions.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auth/login");
        group.MapPost("", async (LoginDto data, HttpContext context, UserRepository repository,
            IPasswordHasher<User> hasher, LoginAttemptTracker tracker) =>
        {
            if (!string.IsNullOrWhiteSpace(data.Email) && !string.IsNullOrWhiteSpace(data.Username))
               return Results.BadRequest(new { message = "Use either email or username, not both." }); 
  
            if ((string.IsNullOrWhiteSpace(data.Email) && string.IsNullOrWhiteSpace(data.Username)) || string.IsNullOrEmpty(data.Password)
                || data.Password.Length > 128)
                return Results.BadRequest(new { message = "Email or username and password are required." });
            bool useUsername = string.IsNullOrWhiteSpace(data.Email);
            string login = (useUsername ? data.Username! : data.Email).Trim().ToLowerInvariant();
            if (login.Length > 254)
                return Results.BadRequest(new { message = "Email or username and password are required." });

            // AV-14: inmatning som inte är ett konto spärras på texten, innan databasen används
            if (tracker.IsBlocked(login))
                return Results.Json(new { message = "Too many failed login attempts. Try again later." },
                    statusCode: StatusCodes.Status429TooManyRequests);

            var user = useUsername ? await repository.GetByUsername(login) : await repository.GetByEmail(login);
            // R-25: spärren räknas per konto, så e-post och användarnamn delar räknare
            string key = user is null ? login : $"user:{user.Id}";
            if (tracker.IsBlocked(key))
                return Results.Json(new { message = "Too many failed login attempts. Try again later." },
                    statusCode: StatusCodes.Status429TooManyRequests);

            if (user is null || hasher.VerifyHashedPassword(user, user.PasswordHash, data.Password)
                == PasswordVerificationResult.Failed)
            {
                tracker.RegisterFailure(key);
                return Results.Unauthorized();
            }
            tracker.Reset(key);
            context.Session.Clear();
            context.Session.SetInt32("UserId", user.Id);
            return Results.Ok(new { user = new UserResponseDto(user.Id, user.Email) });
        });
        group.MapGet("", async (HttpContext context, UserRepository repository) =>
        {
            int? id = context.Session.GetInt32("UserId");
            if (id is null) return Results.Unauthorized();
            var user = await repository.GetById(id.Value);
            return user is null ? Results.Unauthorized()
                : Results.Ok(new { authenticated = true, user = new UserResponseDto(user.Id, user.Email) });
        });
        group.MapDelete("", (HttpContext context) =>
        {
            context.Session.Clear();
            context.Response.Cookies.Delete("SimpleAuctions.Session");
            return Results.NoContent();
        });
    }
}
