using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Polly.CircuitBreaker;

namespace MovieInfoBackend.Helpers;

// What the endpoints have in common: how they cache, how they get from one kind of ID to the other, and how they
// answer when a source lets them down
public static class EndpointHelper
{
    // Caches a value the way everything that is looked up for a request is cached: for a day, or for an hour after it
    // was last used, whichever is over first. (An entry counts as 1 towards the cache's limit; see AddMemoryCache in
    // Program.cs.) Returns the value.
    public static T SetForADay<T>(this IMemoryCache cache, string key, T value)
    {
        return cache.Set(key, value, new MemoryCacheEntryOptions()
            .SetSize(1)
            .SetAbsoluteExpiration(TimeSpan.FromDays(1))
            .SetSlidingExpiration(TimeSpan.FromHours(1)));
    }

    // The answer for a view model, as JSON, cached so that the next request for the same item is answered from memory
    // (an endpoint looks for it there with cache.TryGetValue(key, out IResult? ...) before it looks anything up)
    public static IResult CacheJson<T>(this IMemoryCache cache, string key, T viewModel)
    {
        return cache.SetForADay(key, Results.Json(viewModel));
    }

    // Lets the browser keep an endpoint's answers for the given time, so that reloading a page (or reopening the Home
    // Screen app) doesn't download them again: "private" because they are only for the logged-in user's own browser,
    // not for anything in between that caches. Only answers with data: an error is asked for again the next time. Not
    // in local development, where an answer that changes with the code would be confusing to still see the old one of.
    public static RouteHandlerBuilder CachedByBrowser(this RouteHandlerBuilder builder, TimeSpan time)
    {
        return builder.AddEndpointFilter(async (context, next) =>
        {
            object? result = await next(context);
            if (result is IStatusCodeHttpResult { StatusCode: null or StatusCodes.Status200OK }
                && !context.HttpContext.RequestServices.GetRequiredService<IHostEnvironment>().IsDevelopment())
            {
                context.HttpContext.Response.Headers.CacheControl = $"private, max-age={(int)time.TotalSeconds}";
            }

            return result;
        });
    }

    // The IMDB ID of the item with the given TMDB ID, which `lookUp` gets from the TMDB. Null when no TMDB ID was
    // given, or the TMDB doesn't know it or has no IMDB ID for it: NoImdbId() is the answer for both.
    public static async Task<string?> GetImdbId(int? tmdbId, string cachePrefix, IMemoryCache cache, Func<int, Task<string?>> lookUp)
    {
        if (tmdbId is not int id)
        {
            return null;
        }

        string imdbIdCacheKey = $"{cachePrefix}imdb-{id}";
        if (!cache.TryGetValue(imdbIdCacheKey, out string? imdbId) || imdbId == null)
        {
            imdbId = await lookUp(id);
            if (string.IsNullOrEmpty(imdbId))
            {
                return null;
            }
            cache.SetForADay(imdbIdCacheKey, imdbId);
        }

        return imdbId;
    }

    // The answer to a request that has no IMDB ID and for which GetImdbId() found none. `what` names the item ("Movie").
    public static IResult NoImdbId(string what, int? tmdbId)
    {
        return tmdbId == null
            ? Results.BadRequest("Either imdbId or tmdbId must be provided.")
            : Results.NotFound($"{what} with TMDB ID '{tmdbId}' was not found in the TMDB, or has no IMDB ID.");
    }

    // For data that is an extra (an aspect ratio, a link, the Oscars): when the lookup fails because the source can't
    // be reached or answers with something unreadable, that is logged as a warning and the result is null, instead of
    // the whole request failing. `what` describes the lookup for the log ("Looking up the ... for 'tt0113277'").
    // The compiler fills in the last two parameters, so that the warning is logged as coming from the caller.
    public static async Task<T?> OrNullOnFailure<T>(Func<Task<T?>> lookUp, string what, [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "")
    {
        try
        {
            return await lookUp();
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or BrokenCircuitException or JsonException)
        {
            AppLog.Here(filePath, memberName).Warning(e, $"{what} failed.");
            return default;
        }
    }

    // For an item that was found, but whose details can't be put together because a source they need gave no (usable)
    // answer. That is neither the caller's mistake (400 / 404) nor a bug in this app (500), so it is a 502, with a
    // message the frontend shows as it is. `what` names the item ("movie"), `request` identifies it in the log, and
    // `parts` are the answers that were needed with a name for each, of which the ones that are null get logged.
    public static IResult SourceDataUnavailable(string what, string sources, string request, params (object? Value, string Name)[] parts)
    {
        string missing = string.Join(", ", parts.Where(part => part.Value == null).Select(part => part.Name));
        AppLog.Here().Warning($"The /{what.Replace(" ", "").ToLowerInvariant()} request '{request}' failed: {sources} did not return everything needed (missing: {missing}).");

        return Results.Problem(
            detail: $"The {what} was found, but some of its details could not be loaded from {sources}.",
            statusCode: StatusCodes.Status502BadGateway);
    }
}
