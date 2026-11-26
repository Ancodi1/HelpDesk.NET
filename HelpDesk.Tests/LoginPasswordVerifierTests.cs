using HelpDesk.Api.Authentication;
using HelpDesk.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace HelpDesk.Tests;

public class LoginPasswordVerifierTests
{
    [Fact]
    public void MissingAndWrongCredentialsBothInvokeVerificationAndFail()
    {
        var verifier = new LoginPasswordVerifier(Options.Create(new PasswordHasherOptions()));
        var spy = new SpyHasher();
        Assert.Equal(PasswordVerificationResult.Failed, verifier.Verify(null, "candidate", spy));
        var dummyHash = Assert.Single(spy.Hashes);
        Assert.NotEmpty(Convert.FromBase64String(dummyHash));
        var realHasher = new PasswordHasher<User>(Options.Create(new PasswordHasherOptions()));
        Assert.Equal(PasswordVerificationResult.Failed, realHasher.VerifyHashedPassword(new User(), dummyHash, "candidate"));
        Assert.Equal(PasswordVerificationResult.Failed, verifier.Verify(new User(), "candidate", spy));
        Assert.Equal(dummyHash, spy.Hashes[1]);
        Assert.Equal(PasswordVerificationResult.Failed, verifier.Verify(new User { PasswordHash = "stored-hash" }, "candidate", spy));
        Assert.Equal("stored-hash", spy.Hashes[2]);
    }

    [Fact]
    public void DummyHashCannotAuthenticateEvenIfHasherReportsSuccess()
    {
        var verifier = new LoginPasswordVerifier(Options.Create(new PasswordHasherOptions()));
        var spy = new SpyHasher { Result = PasswordVerificationResult.Success };
        Assert.Equal(PasswordVerificationResult.Failed, verifier.Verify(null, "candidate", spy));
        Assert.Equal(PasswordVerificationResult.Success, verifier.Verify(new User { PasswordHash = "stored-hash" }, "candidate", spy));
    }

    [Fact]
    public void CorruptHashStillRunsDummyVerification()
    {
        var verifier = new LoginPasswordVerifier(Options.Create(new PasswordHasherOptions()));
        var spy = new SpyHasher { ThrowOnStored = true };
        Assert.Equal(PasswordVerificationResult.Failed, verifier.Verify(new User { PasswordHash = "stored-hash" }, "candidate", spy));
        Assert.Equal(2, spy.Hashes.Count);
        Assert.NotEqual(spy.Hashes[0], spy.Hashes[1]);
    }

    private sealed class SpyHasher : IPasswordHasher<User>
    {
        public List<string> Hashes { get; } = [];
        public PasswordVerificationResult Result { get; init; } = PasswordVerificationResult.Failed;
        public bool ThrowOnStored { get; init; }
        public string HashPassword(User user, string password) => throw new NotSupportedException();
        public PasswordVerificationResult VerifyHashedPassword(User user, string hashedPassword, string providedPassword)
        {
            Hashes.Add(hashedPassword);
            if (ThrowOnStored && hashedPassword == "stored-hash") throw new FormatException();
            return Result;
        }
    }
}
