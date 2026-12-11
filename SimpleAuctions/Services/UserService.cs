using Microsoft.AspNetCore.Identity;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using SimpleAuctions.Rules;


namespace SimpleAuctions.Services;

public record RegisterResult(User? User, string? Error);

public class UserService(IUserRepository repository, IPasswordHasher<User> hasher)

{
    public async Task<RegisterResult> Register(string email, string password)

    {
        string? passwordError = UserRules.ValidatePassword(password);
        if (passwordError is not null)
            return new RegisterResult(null, passwordError);

                    var user = new User(0, email, "");                       // tillfällig användare (behövs för hashern)
        string hash = hasher.HashPassword(user, password);       // be hashern hasha lösenordet
        var savedUser = await repository.Create(email, hash);    // spara e-post + HASHEN i databasen
        return new RegisterResult(savedUser, null);              // kvitto: användaren + inget fel
    }   
}