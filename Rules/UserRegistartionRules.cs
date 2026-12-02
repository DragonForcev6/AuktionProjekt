using System.Net.Mail;
namespace SimpleAuctions.Rules;

public static class UserRegistrationRules
{
    public static bool IsValid(string username, string email, string password)
    {
        if (string.IsNullOrEmpty(username)
            || username.Length > 30
            || username.Any(char.IsWhiteSpace))
            return false;

        if (string.IsNullOrEmpty(email)
            || email.Length > 254)
            return false;

        if (!MailAddress.TryCreate(email, out var address)
            || address.Address != email)
            return false;

        if (string.IsNullOrWhiteSpace(password)
            || password.Length > 128)
            return false;

        return true;
    }
}
