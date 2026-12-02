namespace SimpleAuctions.Rules;

public static class UserRegistrationRules
{
    public static string? Validate(string username, string email, string password)
    {
        if (string.IsNullOrEmpty(username)
            || username.Length > 50
            || username.Any(char.IsWhiteSpace))
            return "Username must be between 1 and 50 characters and contain no spaces.";

        if (email.Length > 254)
            return "Email must not exceed 254 characters.";

        if (!System.Net.Mail.MailAddress.TryCreate(email, out var address))
            return "Invalid email format.";

        if (address.Address != email)
            return "Email format is invalid.";

        if (string.IsNullOrWhiteSpace(password))
            return "Password is required.";

        if (password.Length > 128)
            return "Password must not exceed 128 characters.";

        return null;
    }
}