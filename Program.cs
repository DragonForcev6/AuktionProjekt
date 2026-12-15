using Microsoft.AspNetCore.Identity;
using SimpleAuctions.Endpoints;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using SimpleAuctions.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
// AV-14: en gemensam räknare för misslyckade inloggningar (singleton, så att den överlever mellan anrop)
builder.Services.AddSingleton<LoginAttemptTracker>();
// AV-06: stoppa direkt om anslutningssträngen saknas (fail fast),
// i stället för att starta och ge 500 vid första anropet mot databasen.
if (string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("AuctionDatabase")))
    throw new InvalidOperationException("Missing ConnectionStrings:AuctionDatabase");

builder.Services.AddScoped<UserRepository>();
builder.Services.AddScoped<AuctionRepository>();
builder.Services.AddScoped<BidRepository>();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = "SimpleAuctions.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    options.IdleTimeout = TimeSpan.FromMinutes(30);
});
builder.Services.AddProblemDetails();
var app = builder.Build();

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = ex => ex is BadHttpRequestException bad
        ? bad.StatusCode
        : StatusCodes.Status500InternalServerError
});

app.UseSession();

// AV-07: kolla inloggning innan bodyn läses, så att den som inte är
// inloggad får 401 och inte 400 för en felaktig body.
app.Use(async (context, next) =>
{
    if (context.GetEndpoint()?.Metadata.GetMetadata<RequiresLogin>() is not null
        && context.Session.GetInt32("UserId") is null)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return;
    }
    await next();
});

app.MapGet("/", () => Results.Ok(new { message = "Simple Auctions API" }));
app.MapUserEndpoints();
app.MapAuthEndpoints();
app.MapAuctionEndpoints();
app.MapBidEndpoints();
app.MapAdminEndpoints();
app.Run();

public partial class Program { }
