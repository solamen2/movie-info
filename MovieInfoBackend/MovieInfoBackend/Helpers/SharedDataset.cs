namespace MovieInfoBackend.Helpers;

// A dataset that is downloaded whole and then shared by every request (the Academy Awards, the inflation series):
// loaded when it is first asked for, and again once it is older than the caller allows. There is one of these per
// dataset for the whole app (a singleton), while the HTTP clients that load into it are made anew for each request.
//
// The load belongs to no request. It runs on its own, so that:
//   - requests that arrive while it runs wait for the one download instead of starting their own;
//   - a caller that goes away (its request is aborted) only stops its own waiting, not the download the others wait for;
//   - a failed load is remembered for a while (RetryAfterFailure), during which nothing is downloaded: with the site
//     down, each request would otherwise wait for its own attempt to time out;
//   - a dataset that is due for a reload is still served, also while the reload runs and after it fails: an old
//     dataset is better than none.
public class SharedDataset<T>(TimeProvider timeProvider) where T : class
{
    public static readonly TimeSpan RetryAfterFailure = TimeSpan.FromMinutes(1);

    private readonly Lock _lock = new();
    private T? _dataset;
    private DateTimeOffset _loadedAt;
    private DateTimeOffset? _failedAt;
    private Task<T?>? _load;  // The load that is running, if any

    // The dataset, or null when there is none because loading it failed (`load` returned null or could not reach its
    // source). `what` describes the load for the log ("Downloading the ... data"). Only the wait for a first load is
    // ever cancelled by `cancellationToken`.
    public Task<T?> Get(Func<Task<T?>> load, TimeSpan reloadAfter, string what, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            DateTimeOffset now = timeProvider.GetUtcNow();
            bool isDue = _dataset == null || now - _loadedAt >= reloadAfter;
            bool hasFailedRecently = _failedAt is DateTimeOffset failedAt && now - failedAt < RetryAfterFailure;
            if (isDue && !hasFailedRecently)
            {
                // Task.Run, so that none of the load runs inside the lock or as part of this caller's request
                _load ??= Task.Run(() => Load(load, what), CancellationToken.None);
            }

            return _dataset != null || _load == null
                ? Task.FromResult(_dataset)
                : _load.WaitAsync(cancellationToken);
        }
    }

    private async Task<T?> Load(Func<Task<T?>> load, string what)
    {
        T? loaded = null;
        try
        {
            loaded = await load();
        }
        catch (Exception e)
        {
            // Nothing is thrown on: the load is no single request's to fail. The callers get what there is.
            if (EndpointHelper.IsSourceFailure(e))
            {
                AppLog.Here().Warning(e, $"{what} failed.");
            }
            else
            {
                AppLog.Here().Error(e, $"{what} failed unexpectedly.");
            }
        }

        lock (_lock)
        {
            if (loaded == null)
            {
                _failedAt = timeProvider.GetUtcNow();
            }
            else
            {
                _dataset = loaded;
                _loadedAt = timeProvider.GetUtcNow();
                _failedAt = null;
            }
            _load = null;

            return _dataset;
        }
    }
}
