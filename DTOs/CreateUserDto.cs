namespace SimpleAuctions.DTOs;

public record CreateUserDto(
    string Username,
    string Email,
    string Password);