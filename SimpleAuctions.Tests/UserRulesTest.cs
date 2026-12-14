namespace SimpleAuctions.Tests;

using Xunit;
using SimpleAuctions.Rules;
using System.Runtime.CompilerServices;

public class UserRulesTest

{
    [Theory]
    [InlineData(0)]    // tomt
    [InlineData(1)]    // "1", säkerhetsfyndet
    [InlineData(7)]    // precis under gränsen
    [InlineData(129)]  // precis över max

    public void ValidatePassword_ReturnsError_WhenLengthIsInvalid(int length)

    {
        string password = new string('a', length);
        var result = UserRules.ValidatePassword(password);
        Assert.NotNull(result);

    }
    [Theory]
    [InlineData(8)]    // minsta giltiga
    [InlineData(20)]   // vanligt lösenord
    [InlineData(128)]  // största giltiga
    public void ValidatePassword_ReturnsNull_WhenLengthIsValid(int length)
    {
        string password = new string('a', length);
        var result = UserRules.ValidatePassword(password);
        Assert.Null(result);
    }
    [Fact]
    public void ValidatePassword_ReturnsError_WhenOnlyWhitespace()
    {
        var result = UserRules.ValidatePassword("        "); // 8 mellanslag
        Assert.NotNull(result);
    }

    // ---- E-post (C2) ----

    [Theory]
    [InlineData("")]                  // tom
    [InlineData("   ")]               // bara mellanslag
    [InlineData("abc.se")]            // saknar @
    [InlineData("a@")]                // saknar domän
    [InlineData("@b.se")]             // saknar lokal del
    [InlineData("a@@b.se")]           // dubbla @
    [InlineData("a b@c.se")]          // mellanslag inuti
    [InlineData("Namn <a@b.se>")]     // visningsnamn
    public void ValidateEmail_ReturnsError_WhenFormatIsInvalid(string email)
    {
        var result = UserRules.ValidateEmail(email);
        Assert.NotNull(result);
    }

    [Fact]
    public void ValidateEmail_ReturnsError_WhenNull()
    {
        var result = UserRules.ValidateEmail(null);
        Assert.NotNull(result);
    }

    [Theory]
    [InlineData("a@b.se")]            // vanlig adress
    [InlineData("a+x@b.se")]          // plus-adress
    [InlineData("fornamn.efternamn@exempel.com")]
    public void ValidateEmail_ReturnsNull_WhenValid(string email)
    {
        var result = UserRules.ValidateEmail(email);
        Assert.Null(result);
    }

    // Bygger en adress med exakt längd: lokal del på 64 tecken, "@" och en domän
    // där en punkt sätts efter var 63:e tecken (en domänetikett får vara högst 63 tecken).
    private static string EmailWithLength(int length)
    {
        string local = new string('a', 64);
        var domain = new char[length - local.Length - 1];
        for (int i = 0; i < domain.Length; i++)
            domain[i] = (i + 1) % 64 == 0 ? '.' : 'b';
        return local + "@" + new string(domain);
    }

    [Fact]
    public void ValidateEmail_ReturnsNull_WhenLength254()
    {
        string email = EmailWithLength(254); // längsta tillåtna
        Assert.Equal(254, email.Length);
        Assert.Null(UserRules.ValidateEmail(email));
    }

    [Fact]
    public void ValidateEmail_ReturnsError_WhenLength255()
    {
        string email = EmailWithLength(255); // ett tecken för långt
        Assert.Equal(255, email.Length);
        Assert.NotNull(UserRules.ValidateEmail(email));
    }

    // C2-1: avvikelse som ännu inte är åtgärdad. Ta bort Skip när fråga 12 är beslutad och koden fixad.
    [Fact(Skip = "C2-1: a@localhost godkänns. Väntar på beslut i fråga 12")]
    public void ValidateEmail_ReturnsError_WhenDomainHasNoDot()
    {
        var result = UserRules.ValidateEmail("a@localhost");
        Assert.NotNull(result);
    }
}