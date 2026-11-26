using System.Security.Cryptography;
using HelpDesk.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace HelpDesk.Api.Authentication;

// Un único hash ficticio por aplicación, con los mismos parámetros que las contraseñas nuevas.
public sealed class LoginPasswordVerifier
{
    private readonly User dummyUser = new();
    private readonly string dummyHash;

    public LoginPasswordVerifier(IOptions<PasswordHasherOptions> options)
    {
        var hasher = new PasswordHasher<User>(options);
        dummyHash = hasher.HashPassword(dummyUser, Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
    }

    public PasswordVerificationResult Verify(User? user, string password, IPasswordHasher<User> hasher)
    {
        var hasCredential = !string.IsNullOrEmpty(user?.PasswordHash);
        try
        {
            var result = hasher.VerifyHashedPassword(hasCredential ? user! : dummyUser,
                hasCredential ? user!.PasswordHash! : dummyHash, password);
            return hasCredential ? result : PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            // Un hash corrupto puede fallar antes de realizar el trabajo de derivación.
            hasher.VerifyHashedPassword(dummyUser, dummyHash, password);
            return PasswordVerificationResult.Failed;
        }
    }
}
