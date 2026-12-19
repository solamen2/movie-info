using MovieInfoBackend.Helpers;

namespace TestMovieInfoBackend.Helpers;

public class SharedDatasetTests
{
    private static readonly TimeSpan ReloadAfter = TimeSpan.FromDays(7);

    private readonly TestTimeProvider timeProvider = new();
    private readonly SharedDataset<string> dataset;
    private int loads;

    public SharedDatasetTests()
    {
        dataset = new SharedDataset<string>(timeProvider);
    }

    private Task<string?> Get(Func<Task<string?>> load, CancellationToken cancellationToken = default)
    {
        return dataset.Get(() => { Interlocked.Increment(ref loads); return load(); }, ReloadAfter, "Loading the test data", cancellationToken);
    }

    // The dataset once the load that is running in the background has replaced `old`
    private async Task<string?> GetOnceReloaded(string? old)
    {
        for (int tries = 0; tries < 500; tries++)
        {
            if (await Get(() => Task.FromResult<string?>("not loaded: only asked for")) is string current && current != old)
            {
                return current;
            }
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }

        return old;
    }

    [Fact]
    public async Task Get_LoadsOnce_ThenAnswersWithWhatItHas()
    {
        Assert.Equal("first", await Get(() => Task.FromResult<string?>("first")));
        timeProvider.Now += ReloadAfter - TimeSpan.FromSeconds(1);
        Assert.Equal("first", await Get(() => Task.FromResult<string?>("second")));
        Assert.Equal(1, loads);
    }

    [Fact]
    public async Task Get_CallsWhileLoading_WaitForTheOneLoad()
    {
        TaskCompletionSource<string?> loading = new();

        Task<string?>[] calls = [.. Enumerable.Range(0, 8).Select(_ => Get(() => loading.Task))];
        Assert.All(calls, call => Assert.False(call.IsCompleted));
        loading.SetResult("loaded");

        Assert.All(await Task.WhenAll(calls), result => Assert.Equal("loaded", result));
        Assert.Equal(1, loads);
    }

    [Fact]
    public async Task Get_CallerGoesAwayWhileLoading_OnlyThatCallerStopsWaiting()
    {
        TaskCompletionSource<string?> loading = new();
        using CancellationTokenSource goesAway = new();

        Task<string?> leaver = Get(() => loading.Task, goesAway.Token);
        Task<string?> stayer = Get(() => loading.Task);
        await goesAway.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => leaver);
        Assert.False(stayer.IsCompleted);
        loading.SetResult("loaded");

        Assert.Equal("loaded", await stayer);
        Assert.Equal("loaded", await Get(() => Task.FromResult<string?>("second")));
        Assert.Equal(1, loads);
    }

    // The ways a load can fail, by name
    private static readonly Dictionary<string, Func<Task<string?>>> FailingLoads = new()
    {
        ["The source's answer is unusable"] = () => Task.FromResult<string?>(null),
        ["The source can't be reached"] = () => throw new HttpRequestException("No connection"),
        ["The source doesn't answer in time"] = () => throw new TaskCanceledException("Timed out"),
        ["A bug"] = () => throw new InvalidOperationException("A bug"),
    };

    public static TheoryData<string> FailingLoadNames => [.. FailingLoads.Keys];

    [Theory]
    [MemberData(nameof(FailingLoadNames))]
    public async Task Get_LoadFails_IsNull_AndNotTriedAgainForAMinute(string failure)
    {
        Assert.Null(await Get(FailingLoads[failure]));
        timeProvider.Now += SharedDataset<string>.RetryAfterFailure - TimeSpan.FromSeconds(1);
        Assert.Null(await Get(() => Task.FromResult<string?>("too soon")));
        Assert.Equal(1, loads);

        timeProvider.Now += TimeSpan.FromSeconds(1);
        Assert.Equal("loaded", await Get(() => Task.FromResult<string?>("loaded")));
        Assert.Equal(2, loads);
    }

    [Fact]
    public async Task Get_DueForAReload_AnswersWithTheOldDatasetWhileItReloads()
    {
        TaskCompletionSource started = new();
        TaskCompletionSource<string?> reloading = new();
        await Get(() => Task.FromResult<string?>("old"));
        timeProvider.Now += ReloadAfter;

        Assert.Equal("old", await Get(() =>
        {
            started.SetResult();
            return reloading.Task;
        }));
        await started.Task;
        Assert.Equal("old", await Get(() => Task.FromResult<string?>("not loaded: a reload is running")));
        Assert.Equal(2, loads);
        reloading.SetResult("new");

        Assert.Equal("new", await GetOnceReloaded("old"));
        Assert.Equal(2, loads);
    }

    [Theory]
    [MemberData(nameof(FailingLoadNames))]
    public async Task Get_ReloadFails_KeepsAnsweringWithTheOldDataset_AndTriesAgainAfterAMinute(string failure)
    {
        TaskCompletionSource failed = new();
        await Get(() => Task.FromResult<string?>("old"));
        timeProvider.Now += ReloadAfter;

        Assert.Equal("old", await Get(async () =>
        {
            try
            {
                return await FailingLoads[failure]();
            }
            finally
            {
                failed.SetResult();
            }
        }));
        await failed.Task;
        await Task.Delay(50, TestContext.Current.CancellationToken);  // for the failure to be noted, which is after the load ends
        Assert.Equal("old", await Get(() => Task.FromResult<string?>("too soon")));
        Assert.Equal(2, loads);

        timeProvider.Now += SharedDataset<string>.RetryAfterFailure;
        Assert.Equal("old", await Get(() => Task.FromResult<string?>("new")));  // which starts the reload
        Assert.Equal("new", await GetOnceReloaded("old"));
        Assert.Equal(3, loads);
    }
}
