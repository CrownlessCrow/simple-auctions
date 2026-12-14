using System.Net.Mail;

namespace SimpleAuctions.Rules;

public static class UserRules
{
    // Förväntar sig en redan trimmad och gemen e-post (det görs i endpointen).
    public static string? ValidateEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Length > 254) // max 254 tecken
            return "En giltig e-postadress krävs.";

        if (!MailAddress.TryCreate(email, out var address) || address.Address != email)
            return "En giltig e-postadress krävs.";

        return null; // ok
    }

    public static string? ValidatePassword(string? password)

    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8) // minst 8 tecken
            return "Lösenordet måste ha minst 8 tecken.";

        if (password.Length > 128) // max 128 tecken
            return "Lösenordet får ha högst 128 tecken.";
        return null; // ok
    }

}