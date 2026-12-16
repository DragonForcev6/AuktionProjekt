namespace SimpleAuctions.DTOs;

public record LoginDto(string Email, string Password, string? Username = null);
