using HelpDesk.Api.Demo;
using Npgsql;

namespace HelpDesk.Tests;

public class DemoStartupRetryTests
{
    [Fact]
    public async Task RetriesTransientFailuresWithBoundedDelays()
    {
        var attempts = 0;
        var waits = new List<TimeSpan>();
        await DemoStartupRetry.RunAsync(() =>
        {
            if (++attempts < 3) throw new DemoConnectionUnavailableException();
            return Task.CompletedTask;
        }, default, (duration, _) => { waits.Add(duration); return Task.CompletedTask; });
        Assert.Equal(3, attempts);
        Assert.Equal(new[] { TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2) }, waits);
    }

    [Fact]
    public async Task ExhaustionIsBoundedAndDoesNotExposeProviderDiagnostics()
    {
        var attempts = 0;
        var error = await Assert.ThrowsAsync<DemoConnectionUnavailableException>(() =>
            DemoStartupRetry.RunAsync(() =>
            {
                attempts++;
                throw new NpgsqlException("private diagnostic", new TimeoutException());
            }, default, (_, _) => Task.CompletedTask));
        Assert.Equal(3, attempts);
        Assert.Null(error.InnerException);
        Assert.DoesNotContain("private diagnostic", error.ToString());
    }

    [Theory]
    [InlineData("28P01")]
    [InlineData("28000")]
    [InlineData("42501")]
    [InlineData("42P01")]
    [InlineData("3D000")]
    public async Task NeverRetriesAuthenticationPermissionsOrSchema(string state)
    {
        var attempts = 0;
        await Assert.ThrowsAsync<PostgresException>(() => DemoStartupRetry.RunAsync(() =>
        {
            attempts++;
            throw new PostgresException("rejected", "ERROR", "ERROR", state);
        }, default, (_, _) => throw new Exception("Unexpected retry")));
        Assert.Equal(1, attempts);
    }

    [Fact]
    public async Task DoesNotRetrySecurityVerificationOrCancellation()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => DemoStartupRetry.RunAsync(
            () => throw new InvalidOperationException("Identity mismatch"), default,
            (_, _) => throw new Exception("Unexpected retry")));
        using var cancellation = new CancellationTokenSource();
        var attempts = 0;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => DemoStartupRetry.RunAsync(() =>
        {
            attempts++;
            throw new DemoConnectionUnavailableException();
        }, cancellation.Token, (_, _) => { cancellation.Cancel(); return Task.CompletedTask; }));
        Assert.Equal(1, attempts);
    }
}
