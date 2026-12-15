namespace SimpleAuctions.DTOs;

public record CreateAuctionDto(string Name, DateTimeOffset EndTime,
    decimal StartPrice = 0, string? Description = null);
