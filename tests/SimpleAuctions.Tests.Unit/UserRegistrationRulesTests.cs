using SimpleAuctions.Rules;

namespace SimpleAuctions.Tests.Unit;

public class UserRegistrationRulesTests
{
    // AV-14: minst 12 tecken, stor och liten bokstav, siffra
    [Theory]
    [InlineData("Abcdefghij12")]
    [InlineData("DemoPassword123!")] // special tecken tillåtna men inget krav.
    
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

    [Theory]
    [InlineData(50)] // användarnamn med 50 tecken
    public void Validate_ValidUsername_ReturnsNull(int length)
    {
        string username = new string('a', length);

        Assert.Null(UserRegistrationRules.Validate(username, "test@example.test", "Abcdefghij12"));
    }

    [Theory]
    [InlineData(254)] //e-post med 254 tecken
    public void Validate_ValidEmail_ReturnsNull(int length)
    {
         string email = new string('a', length - 13) + "@example.test";

        Assert.Null(UserRegistrationRules.Validate("testare", email, "Abcdefghij12"));
    }

    [Theory]
    [InlineData("")] // tom rad
    [InlineData("Test are")] // mellanslag
    public void Validate_InvalidUsername_ReturnsNotNull(string username)
    {
        Assert.NotNull(UserRegistrationRules.Validate(username, "test@example.test", "Abcdefghij12"));
    }

    [Theory]
    [InlineData(51)] // ett tecken över
    public void Validate_TooLongUsername_ReturnsNotNull(int length)
    {
        string username = new string('a', length); // "aaa...a", 51 st.

        Assert.NotNull(UserRegistrationRules.Validate(username, "test@example.test", "Abcdefghij12"));
    }

    [Theory]
    [InlineData("inte-en-epost")] 
    public void Validate_InvalidEmail_ReturnsNotNull(string email)
    {
        Assert.NotNull(UserRegistrationRules.Validate("testare", email, "Abcdefghij12"));
    }

    [Theory]
    [InlineData(255)] // epost med för många tecken
    public void Validate_TooLongEmail_ReturnsNotNull(int length)
    {
        string email = new string('a', length -13) + "@example.test";

        Assert.NotNull(UserRegistrationRules.Validate("testare", email, "Abcdefghij12"));
    }
 
}