namespace SimpleAuctions.Rules;

public static class LoginRules
{
    public const int MaxFailedAttempts = 5;

    public static bool IsBlocked(int failedAttempts)
    {
        return failedAttempts >= MaxFailedAttempts; // 5 eller fler fel försök = spärr
    }
}