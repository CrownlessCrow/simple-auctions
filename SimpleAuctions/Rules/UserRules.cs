using System.Net.Mail;

namespace SimpleAuctions.Rules;

public static class UserRules
{
    // Förväntar sig en redan trimmad och gemen e-post (det görs i endpointen).
    public static string? ValidateEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Length > 254) // max 254 tecken
            return "A valid email is required.";

        if (!MailAddress.TryCreate(email, out var address) || address.Address != email)
            return "A valid email is required.";

        return null; // ok
    }

    public static string? ValidatePassword(string? password)

    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8) // minst 8 tecken
            return "Password must be at least 8 characters.";

        if (password.Length > 128) // max 128 tecken
            return "Password must be at most 128 characters.";
        return null; // ok
    }

}