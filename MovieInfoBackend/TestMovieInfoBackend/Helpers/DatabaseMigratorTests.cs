using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;
using MovieInfoBackend;
using MovieInfoBackend.Helpers;

namespace TestMovieInfoBackend.Helpers;

public class DatabaseMigratorTests
{
    // A migrator whose first `failures` attempts fail, and whose waits between attempts are over at once (or, with
    // `waitsEnd` false, only when the app stops)
    private sealed class TestMigrator(IHostApplicationLifetime lifetime, int failures, bool waitsEnd = true)
        : DatabaseMigrator(Mock.Of<IServiceScopeFactory>(), lifetime)
    {
        public int Attempts { get; private set; }
        public List<TimeSpan> Waits { get; } = [];

        protected override Task Migrate(CancellationToken cancellationToken)
        {
            Attempts++;
            return Attempts <= failures ? throw new InvalidOperationException("The database can't be reached") : Task.CompletedTask;
        }

        protected override Task Wait(TimeSpan time, CancellationToken cancellationToken)
        {
            Waits.Add(time);
            return waitsEnd ? Task.CompletedTask : Task.Delay(Timeout.Infinite, cancellationToken);
        }
    }

    private static IHostApplicationLifetime GetLifetime(bool started)
    {
        Mock<IHostApplicationLifetime> lifetime = new();
        lifetime.Setup(l => l.ApplicationStarted).Returns(new CancellationToken(canceled: started));

        return lifetime.Object;
    }

    [Fact]
    public async Task Migrator_AppHasStarted_MigratesOnce()
    {
        using TestMigrator migrator = new(GetLifetime(started: true), failures: 0);

        await migrator.StartAsync(TestContext.Current.CancellationToken);
        await migrator.ExecuteTask!;

        Assert.Equal(1, migrator.Attempts);
        Assert.Empty(migrator.Waits);
    }

    [Fact]
    public async Task Migrator_AppHasNotStartedYet_DoesNotMigrate()
    {
        using TestMigrator migrator = new(GetLifetime(started: false), failures: 0);

        await migrator.StartAsync(TestContext.Current.CancellationToken);
        await Task.Delay(50, TestContext.Current.CancellationToken);
        Assert.Equal(0, migrator.Attempts);
        await migrator.StopAsync(TestContext.Current.CancellationToken);

        Assert.Equal(0, migrator.Attempts);
        Assert.True(migrator.ExecuteTask!.IsCompletedSuccessfully);
    }

    [Fact]
    public async Task Migrator_MigrationFails_TriesAgainUntilItSucceeds_WaitingLongerEachTimeUpToTheMaximum()
    {
        using TestMigrator migrator = new(GetLifetime(started: true), failures: 8);

        await migrator.StartAsync(TestContext.Current.CancellationToken);
        await migrator.ExecuteTask!;

        Assert.Equal(9, migrator.Attempts);
        Assert.Equal(
            [.. new[] { 5, 10, 20, 40, 80, 160 }.Select(seconds => TimeSpan.FromSeconds(seconds)), ProgramConfig.MaxTimeBetweenDatabaseMigrationAttempts, ProgramConfig.MaxTimeBetweenDatabaseMigrationAttempts],
            migrator.Waits);
    }

    // A failed migration must neither end the app (which an exception out of a background service does) nor the attempts
    [Fact]
    public async Task Migrator_AppStopsWhileWaitingToTryAgain_EndsWithoutAnError()
    {
        using TestMigrator migrator = new(GetLifetime(started: true), failures: int.MaxValue, waitsEnd: false);

        await migrator.StartAsync(TestContext.Current.CancellationToken);
        Assert.False(migrator.ExecuteTask!.IsCompleted);
        await migrator.StopAsync(TestContext.Current.CancellationToken);

        Assert.True(migrator.ExecuteTask!.IsCompletedSuccessfully);
        Assert.Equal(1, migrator.Attempts);
        Assert.Single(migrator.Waits);
    }
}
