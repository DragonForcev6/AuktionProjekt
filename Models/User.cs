namespace SimpleAuctions.Models
{
    public record User(
        int Id,
        string Email,
        string PasswordHash,
        string? Username = null,
        bool IsAdmin = false
    );
}