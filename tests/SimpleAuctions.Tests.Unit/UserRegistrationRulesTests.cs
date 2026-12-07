using SimpleAuctions.Rules;

namespace SimpleAuctions.Tests.Unit;

public class UserRegistrationRulesTests
{
    // AV-14: minst 12 tecken, stor och liten bokstav, siffra
    [Theory]
    [InlineData("Abcdefghij12")]
    [InlineData("DemoPassword123!")]
    
    public void Validate_ValidPassword_ReturnsNull(string password)
    {
        Assert.Null(UserRegistrationRules.Validate("testare", "test@example.test", password));
    }

    [Theory] 
    [InlineData("Abcdefghij1")] // 11 tecken, precis under gränsen
    [InlineData("abcdefghij12")] // ingen stor bokstav
    [InlineData("ABCDEFGHIJ12")] // inga små bokstäver
    [InlineData("Abcdefghijkl")] // ingen siffra

    public void Validate_WeakPassword_ReturnsNotNull(string password)
    {
        Assert.NotNull(UserRegistrationRules.Validate("testare", "test@example.test", password));
    }
}

