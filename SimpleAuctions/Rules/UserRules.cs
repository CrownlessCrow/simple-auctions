namespace SimpleAuctions.Rules;

public static class UserRules
{

    public static string? ValidatePassword(string? password)

    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8) // minst 8 tecken
            return "Password must be at least 8 characters.";

        if (password.Length > 128) // max 128 tecken
            return "Password must be at most 128 characters.";
        return null; // ok
    }

}