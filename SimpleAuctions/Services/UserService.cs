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

            throw new NotImplementedException();
    }   
}