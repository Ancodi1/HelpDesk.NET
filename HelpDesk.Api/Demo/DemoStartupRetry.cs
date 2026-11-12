using Npgsql;

namespace HelpDesk.Api.Demo;

// No inner exception: provider diagnostics can contain private connection information.
public sealed class DemoConnectionUnavailableException : Exception
{
    public DemoConnectionUnavailableException() : base("Conexión demo temporalmente no disponible.") { }
}

public static class DemoStartupRetry
{
    public static bool IsTransient(Exception error) => error switch
    {
        DemoConnectionUnavailableException => true,
        // Explicit server states only; never retry authentication, permissions or schema errors.
        PostgresException postgres => postgres.SqlState is "08000" or "08001" or "08003" or "08006"
            or "08007" or "08P01" or "57P01" or "57P02" or "57P03" or "53300",
        NpgsqlException provider => provider.IsTransient,
        _ => false
    };

    public static async Task RunAsync(Func<Task> verify, CancellationToken cancellation,
        Func<TimeSpan, CancellationToken, Task>? delay = null)
    {
        delay ??= (duration, token) => Task.Delay(duration, token);
        for (var attempt = 0; ; attempt++)
        {
            cancellation.ThrowIfCancellationRequested();
            try
            {
                await verify();
                return;
            }
            catch (Exception error) when (!cancellation.IsCancellationRequested && IsTransient(error))
            {
                if (attempt == 2) throw new DemoConnectionUnavailableException();
                await delay(TimeSpan.FromSeconds(attempt + 1), cancellation);
            }
        }
    }
}
