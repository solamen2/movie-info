using Microsoft.EntityFrameworkCore;
using MovieInfoBackend.Areas.Identity.Data;

namespace MovieInfoBackend.Helpers;

// Brings the database up to date with the app's migrations, in the background, once the app is listening. Not before:
// connecting to the database takes a few seconds (far longer when it has to wake up first, as the serverless databases
// here do), which every cold start would otherwise spend unable to serve even the static pages or to answer the
// host's health check.
//
// The price of not waiting is that the app serves requests before it knows that its database is up to date, so a
// failed migration must not go unnoticed. Each failure is logged as an error, and the migration is tried again, after
// a wait that doubles each time up to ProgramConfig.MaxTimeBetweenDatabaseMigrationAttempts, until it succeeds or the
// app stops. The app is not stopped over it: everything that needs no database would go down with it, and a host
// that restarts the app would only get the same failure sooner.
public class DatabaseMigrator(IServiceScopeFactory scopeFactory, IHostApplicationLifetime lifetime) : BackgroundService
{
    public static readonly TimeSpan TimeBeforeSecondAttempt = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);
            using CancellationTokenRegistration registration = lifetime.ApplicationStarted.Register(() => started.TrySetResult());
            await started.Task.WaitAsync(stoppingToken);

            TimeSpan wait = TimeBeforeSecondAttempt;
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    AppLog.Here().Information("Migrating database...");
                    await Migrate(stoppingToken);
                    AppLog.Here().Information("Database migrated.");
                    return;
                }
                catch (Exception e) when (e is not OperationCanceledException)
                {
                    AppLog.Here().Error(e, "Database migration failed (attempt {Attempt}). Trying again in {Wait}.", attempt, wait);
                }

                await Wait(wait, stoppingToken);
                wait = wait * 2 < ProgramConfig.MaxTimeBetweenDatabaseMigrationAttempts ? wait * 2 : ProgramConfig.MaxTimeBetweenDatabaseMigrationAttempts;
            }
        }
        catch (OperationCanceledException e)
        {
            // The app is stopping, which is how the waiting ends
            AppLog.Here().Information(e, "No longer migrating the database: the app is stopping.");
        }
    }

    protected virtual async Task Migrate(CancellationToken cancellationToken)
    {
        await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
        MovieInfoDbContext db = scope.ServiceProvider.GetRequiredService<MovieInfoDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }

    protected virtual Task Wait(TimeSpan time, CancellationToken cancellationToken)
    {
        return Task.Delay(time, cancellationToken);
    }
}
