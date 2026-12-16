using System.Collections.Concurrent; //Verktygslåda attempts och email
using Microsoft.AspNetCore.Identity;
using SimpleAuctions.DTOs;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Endpoints;

public static class AuthEndpoints
{
    private static readonly ConcurrentDictionary<string, int> FailedAttempts = new();
    public static void MapAuthEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auth/login");
        group.MapPost("", async (LoginDto data, HttpContext context, IUserRepository repository,
            IPasswordHasher<User> hasher) =>
        {
            if (string.IsNullOrWhiteSpace(data.Email) || string.IsNullOrEmpty(data.Password)
                || data.Email.Length > 254 || data.Password.Length > 128)
                return Results.BadRequest(new { message = "E-post och lösenord krävs." });

            var email = data.Email.Trim().ToLowerInvariant();

            // Spärrad? Kolla innan lösenordet ens testas
            if (LoginRules.IsBlocked(FailedAttempts.GetValueOrDefault(email)))
                return Results.Json(
                    new { message = "För många misslyckade inloggningsförsök." },
                    statusCode: StatusCodes.Status429TooManyRequests);

            var user = await repository.GetByEmail(email);
            if (user is null || hasher.VerifyHashedPassword(user, user.PasswordHash, data.Password)
                == PasswordVerificationResult.Failed)
            {
                FailedAttempts.AddOrUpdate(email, 1, (_, antal) => antal + 1);
                return Results.Json(new { message = "Fel e-post eller lösenord." }, statusCode: 401); // räkna ett fel försök till för e-posten
            }

            FailedAttempts.TryRemove(email, out _);// rätt lösenord: nollställ räknaren

            context.Session.Clear();
            context.Session.SetInt32("UserId", user.Id);
            return Results.Ok(new { user = new UserResponseDto(user.Id, user.Email) });
        });
        group.MapGet("", async (HttpContext context, IUserRepository repository) =>
        {
            int? id = context.Session.GetInt32("UserId");
            if (id is null) return Results.Json(new { message = "Du behöver vara inloggad." }, statusCode: 401);
            var user = await repository.GetById(id.Value);
            return user is null ? Results.Json(new { message = "Du behöver vara inloggad." }, statusCode: 401)
            : Results.Ok(new { authenticated = true, user = new UserResponseDto(user.Id, user.Email) });
        });
        group.MapDelete("", (HttpContext context) =>
        {
            context.Session.Clear();
            context.Response.Cookies.Delete("SimpleAuctions.Session");
            return Results.NoContent();
        });
    }
}
