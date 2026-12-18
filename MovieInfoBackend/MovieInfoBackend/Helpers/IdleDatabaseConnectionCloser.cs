using System.Diagnostics.CodeAnalysis;
using Microsoft.Data.SqlClient;

namespace MovieInfoBackend.Helpers;

// Closes the database connections that are waiting in the connection pool to be used again, every
// ProgramConfig.DatabaseConnectionIdleTime, so that none is ever left open for long after its last use. (A connection
// that is in use is not touched: it is closed when it is done instead of going back to the pool.)
//
// Why: Fly.io suspends the machine after the site has been idle for a few minutes, and a connection that is open
// then does not survive it, though it looks as if it did. The first query after the machine woke up was sent on such a
// connection, waited out the whole 30-second command timeout and then failed: a login, or any page opened with a
// login cookie (whose user is checked against the database every half hour). On its own the pool only closes
// connections that have been unused for four to eight minutes, which is after the machine is suspended.
//
// The pool is kept, rather than turned off ("Pooling=false" in the connection string), because one login is several
// queries, each of which would then open a connection of its own: logins took about 0.4 seconds longer that way.
[ExcludeFromCodeCoverage]
public class IdleDatabaseConnectionCloser : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using PeriodicTimer timer = new(ProgramConfig.DatabaseConnectionIdleTime);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                SqlConnection.ClearAllPools();
            }
        }
        catch (OperationCanceledException e)
        {
            // The app is stopping, which is how the wait for the next round ends
            AppLog.Here().Information(e, "No longer closing idle database connections: the app is stopping.");
        }
    }
}
