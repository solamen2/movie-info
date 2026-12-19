using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Net.Http.Headers;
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
    // (an endpoint looks for it there with cache.TryGetValue(key, out IResult? ...) before it looks anything up).
    //
    // `isComplete` is false when one of the item's extras is missing only because its lookup failed (see
    // OrNullOnFailure). Such an answer is good enough to show, but not to keep: it is cached for
    // ProgramConfig.IncompleteAnswerCacheTime only, so that a burst of requests doesn't repeat the failing lookup each
    // time, and the browser is not told to keep it at all (see IncompleteResult). The next request after that looks
    // everything up again.
    public static IResult CacheJson<T>(this IMemoryCache cache, string key, T viewModel, bool isComplete)
    {
        return isComplete
            ? cache.SetForADay(key, Results.Json(viewModel))
            : cache.Set<IResult>(key, new IncompleteResult(Results.Json(viewModel)), new MemoryCacheEntryOptions()
                .SetSize(1)
                .SetAbsoluteExpiration(ProgramConfig.IncompleteAnswerCacheTime));
    }

    // The answer for a dataset that is the same for every request until it is loaded again (the Oscars, the inflation
    // series), as JSON that is written only once per load: `dataset` is the object that is replaced by a reload, and
    // `body` what is sent of it. The answer carries an ETag, so a browser that asks whether its copy is still good
    // gets a 304 without the body. (The Oscars are some megabytes of JSON, which every request used to write anew.)
    public static IResult JsonSerializedOnce<T>(object dataset, T body, JsonSerializerOptions serializerOptions)
    {
        return SerializedDatasets.GetValue(dataset, _ =>
        {
            byte[] json = JsonSerializer.SerializeToUtf8Bytes(body, serializerOptions);
            // A weak tag, as the response compression makes the bytes that are sent differ by what the browser accepts
            EntityTagHeaderValue entityTag = new($"\"{Convert.ToHexString(SHA256.HashData(json), 0, 16)}\"", isWeak: true);

            return Results.Bytes(json, "application/json; charset=utf-8", entityTag: entityTag);
        });
    }

    // By dataset, and gone with it: an entry does not keep its dataset alive
    private static readonly ConditionalWeakTable<object, IResult> SerializedDatasets = [];

    // Lets the browser keep an endpoint's answers for the given time, so that reloading a page (or reopening the Home
    // Screen app) doesn't download them again: "private" because they are only for the logged-in user's own browser,
    // not for anything in between that caches. Only answers with data: an error is asked for again the next time, and
    // so is an answer that lacks some of its data (an IncompleteResult, which is neither of the kinds below). Not in
    // local development, where an answer that changes with the code would be confusing to still see the old one of.
    public static RouteHandlerBuilder CachedByBrowser(this RouteHandlerBuilder builder, TimeSpan time)
    {
        return builder.AddEndpointFilter(async (context, next) =>
        {
            object? result = await next(context);
            // The second kind is what JsonSerializedOnce answers with
            if (result is IStatusCodeHttpResult { StatusCode: null or StatusCodes.Status200OK } or FileContentHttpResult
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

    // The answer to a request whose IMDB ID is not one (see ImdbIdHelper). `prefix` is what an ID of the kind expected
    // starts with: "tt" for a movie or TV series, "nm" for a person.
    public static IResult InvalidImdbId(string prefix)
    {
        return Results.BadRequest($"imdbId must be an IMDB ID: '{prefix}' followed by digits.");
    }

    // The answer to a request that has no IMDB ID and for which GetImdbId() found none. `what` names the item ("Movie").
    public static IResult NoImdbId(string what, int? tmdbId)
    {
        return tmdbId == null
            ? Results.BadRequest("Either imdbId or tmdbId must be provided.")
            : Results.NotFound($"{what} with TMDB ID '{tmdbId}' was not found in the TMDB, or has no IMDB ID.");
    }

    // What a call to one of the sites the data comes from fails with when the site, not this app, is at fault: it
    // can't be reached or answers with an error (HttpRequestException, see HttpClientExtensions), takes too long
    // (TaskCanceledException), has failed so often that it is left alone for a while (BrokenCircuitException, see
    // AddApiHttpClient in Program.cs), or answers with something unreadable (JsonException).
    public static bool IsSourceFailure(Exception e)
    {
        return e is HttpRequestException or TaskCanceledException or BrokenCircuitException or JsonException;
    }

    // For data that is an extra (an aspect ratio, a link, the OMDB's ratings): when the lookup fails because the source
    // can't be reached or answers with something unreadable, that is logged as a warning and the result is null,
    // instead of the whole request failing. `what` describes the lookup for the log ("Looking up the ... for
    // 'tt0113277'"). Not when the request itself was aborted, which is what `cancellationToken` tells: that is no
    // failure of the source, and there is no one left to answer.
    // The compiler fills in the last two parameters, so that the warning is logged as coming from the caller.
    public static async Task<T?> OrNullOnFailure<T>(Func<Task<T?>> lookUp, string what, CancellationToken cancellationToken = default,
        [CallerFilePath] string filePath = "", [CallerMemberName] string memberName = "")
    {
        try
        {
            return await lookUp();
        }
        catch (Exception e) when (IsSourceFailure(e) && !cancellationToken.IsCancellationRequested)
        {
            // `what` can name what a request asked for (an ID, a search), hence OnOneLine
            AppLog.Here(filePath, memberName).Warning(e, "{What:l} failed.", AppLog.OnOneLine(what));
            return default;
        }
    }

    // For the data an answer can't do without (the TMDB's, the IMDB suggestion): when a lookup that isn't wrapped in
    // OrNullOnFailure fails because of its source (see IsSourceFailure), the request is answered with a 502 and a
    // message the frontend shows as it is, instead of a 500 as for a bug in this app. A source that fails is thereby
    // also told apart from one that doesn't know the item, which is a 404. `what` names what was asked for ("movie").
    public static RouteHandlerBuilder SourceFailuresAsBadGateway(this RouteHandlerBuilder builder, string what)
    {
        return builder.AddEndpointFilter(async (context, next) =>
        {
            try
            {
                return await next(context);
            }
            catch (Exception e) when (IsSourceFailure(e))
            {
                if (context.HttpContext.RequestAborted.IsCancellationRequested)
                {
                    // The caller went away, which ended the lookups: no one reads this, but it is what gets logged
                    return Results.StatusCode(StatusCodes.Status499ClientClosedRequest);
                }

                AppLog.Here().Warning(e, "The {What} request '{QueryString}' failed: a source it needs could not be reached or gave an unusable answer.",
                    what, AppLog.OnOneLine(context.HttpContext.Request.QueryString.Value));
                return Results.Problem(
                    detail: $"The {what} could not be loaded, because one of the sites its data comes from is not available. Please try again later.",
                    statusCode: StatusCodes.Status502BadGateway);
            }
        });
    }

    // For an item that was found, but whose details can't be put together because a source they need gave no (usable)
    // answer. That is neither the caller's mistake (400 / 404) nor a bug in this app (500), so it is a 502, with a
    // message the frontend shows as it is. `what` names the item ("movie"), `request` identifies it in the log, and
    // `parts` are the answers that were needed with a name for each, of which the ones that are null get logged.
    public static IResult SourceDataUnavailable(string what, string sources, string request, params (object? Value, string Name)[] parts)
    {
        string missing = string.Join(", ", parts.Where(part => part.Value == null).Select(part => part.Name));
        AppLog.Here().Warning("The /{Endpoint:l} request '{Request:l}' failed: {Sources:l} did not return everything needed (missing: {Missing:l}).",
            what.Replace(" ", "", StringComparison.Ordinal).ToLowerInvariant(), AppLog.OnOneLine(request), sources, missing);

        return Results.Problem(
            detail: $"The {what} was found, but some of its details could not be loaded from {sources}.",
            statusCode: StatusCodes.Status502BadGateway);
    }
}

// An answer that lacks some of its data because a lookup failed (see CacheJson). It is sent as the answer it wraps,
// but is on purpose not one of the kinds of answer that CachedByBrowser lets the browser keep.
public sealed class IncompleteResult(IResult result) : IResult
{
    public Task ExecuteAsync(HttpContext httpContext)
    {
        return result.ExecuteAsync(httpContext);
    }
}
