using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using MovieInfoBackend.Helpers;
using Polly.CircuitBreaker;

namespace TestMovieInfoBackend.Helpers;

public class EndpointHelperTests
{
    [Fact]
    public void CacheJson_ReturnsTheAnswerItCached()
    {
        IMemoryCache cache = MockHttp.Cache();

        IResult result = cache.CacheJson("key", new[] { 1, 2 }, isComplete: true);

        Assert.IsType<JsonHttpResult<int[]>>(result);
        Assert.True(cache.TryGetValue("key", out IResult? cached));
        Assert.Same(result, cached);
    }

    [Fact]
    public async Task CacheJson_IncompleteAnswer_IsCachedAsOneTheBrowserMayNotKeep_AndSentAsTheAnswerItIs()
    {
        IMemoryCache cache = MockHttp.Cache();

        IResult result = cache.CacheJson("key", new[] { 1, 2 }, isComplete: false);

        Assert.IsType<IncompleteResult>(result);
        Assert.IsNotType<IStatusCodeHttpResult>(result, exactMatch: false);  // which is what CachedByBrowser goes by
        Assert.True(cache.TryGetValue("key", out IResult? cached));
        Assert.Same(result, cached);
        Assert.Equal("[1,2]", await Execute(result));
    }

    [Fact]
    public async Task JsonSerializedOnce_SameDataset_IsTheSameAnswer_WithATagOfItsContents()
    {
        object dataset = new();
        object reloadedDataset = new();

        IResult result = EndpointHelper.JsonSerializedOnce(dataset, new[] { 1, 2 }, JsonSerializerOptions.Web);

        FileContentHttpResult file = Assert.IsType<FileContentHttpResult>(result);
        Assert.Equal("application/json; charset=utf-8", file.ContentType);
        Assert.NotNull(file.EntityTag);
        Assert.True(file.EntityTag.IsWeak);
        Assert.Equal("[1,2]", await Execute(result));
        Assert.Same(result, EndpointHelper.JsonSerializedOnce(dataset, new[] { 1, 2 }, JsonSerializerOptions.Web));
        // Another load of the same contents is another answer with the same tag; other contents have another tag
        FileContentHttpResult reloaded = Assert.IsType<FileContentHttpResult>(EndpointHelper.JsonSerializedOnce(reloadedDataset, new[] { 1, 2 }, JsonSerializerOptions.Web));
        Assert.NotSame(file, reloaded);
        Assert.Equal(file.EntityTag, reloaded.EntityTag);
        Assert.NotEqual(file.EntityTag, Assert.IsType<FileContentHttpResult>(EndpointHelper.JsonSerializedOnce(new object(), new[] { 3 }, JsonSerializerOptions.Web)).EntityTag);
    }

    // What the result sends as its body
    private static async Task<string> Execute(IResult result)
    {
        ServiceCollection services = new();
        services.AddLogging();
        DefaultHttpContext httpContext = new() { RequestServices = services.BuildServiceProvider() };
        using MemoryStream body = new();
        httpContext.Response.Body = body;

        await result.ExecuteAsync(httpContext);

        return Encoding.UTF8.GetString(body.ToArray());
    }

    [Fact]
    public async Task GetImdbId_LooksTheIdUpOnce_ThenAnswersFromTheCache()
    {
        IMemoryCache cache = MockHttp.Cache();
        int lookUps = 0;
        Task<string?> LookUp(int tmdbId)
        {
            lookUps++;
            return Task.FromResult<string?>($"tt{tmdbId}");
        }

        Assert.Equal("tt603", await EndpointHelper.GetImdbId(603, "movie-", cache, LookUp));
        Assert.Equal("tt603", await EndpointHelper.GetImdbId(603, "movie-", cache, LookUp));
        Assert.Equal(1, lookUps);
        // Another kind of item with the same TMDB ID is another item
        Assert.Equal("tt603", await EndpointHelper.GetImdbId(603, "person-", cache, LookUp));
        Assert.Equal(2, lookUps);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task GetImdbId_NoImdbIdFound_ReturnsNullAndCachesNothing(string? foundImdbId)
    {
        IMemoryCache cache = MockHttp.Cache();
        int lookUps = 0;
        Task<string?> LookUp(int tmdbId)
        {
            lookUps++;
            return Task.FromResult(foundImdbId);
        }

        Assert.Null(await EndpointHelper.GetImdbId(603, "movie-", cache, LookUp));
        Assert.Null(await EndpointHelper.GetImdbId(603, "movie-", cache, LookUp));
        Assert.Equal(2, lookUps);
    }

    [Fact]
    public async Task GetImdbId_NoTmdbId_ReturnsNullWithoutLookingAnythingUp()
    {
        Assert.Null(await EndpointHelper.GetImdbId(null, "movie-", MockHttp.Cache(), _ => throw new InvalidOperationException("Must not be called")));
    }

    [Fact]
    public void InvalidImdbId_IsABadRequestThatShowsWhatAnIdLooksLike()
    {
        BadRequest<string> badRequest = Assert.IsType<BadRequest<string>>(EndpointHelper.InvalidImdbId("tt"));
        Assert.Equal("imdbId must be an IMDB ID: 'tt' followed by digits.", badRequest.Value);
    }

    [Fact]
    public void NoImdbId_IsABadRequestWithoutATmdbId_AndNotFoundWithOne()
    {
        Assert.IsType<BadRequest<string>>(EndpointHelper.NoImdbId("Movie", null));

        NotFound<string> notFound = Assert.IsType<NotFound<string>>(EndpointHelper.NoImdbId("Movie", 603));
        Assert.Equal("Movie with TMDB ID '603' was not found in the TMDB, or has no IMDB ID.", notFound.Value);
    }

    [Fact]
    public async Task OrNullOnFailure_ReturnsTheResult_OrNullWhenTheSourceFails()
    {
        Assert.Equal("found", await EndpointHelper.OrNullOnFailure(() => Task.FromResult<string?>("found"), "Looking up"));
        Assert.Null(await EndpointHelper.OrNullOnFailure<string>(() => throw new HttpRequestException("No connection"), "Looking up"));
        Assert.Null(await EndpointHelper.OrNullOnFailure<string>(() => throw new TaskCanceledException("Timed out"), "Looking up"));
        Assert.Null(await EndpointHelper.OrNullOnFailure<string>(() => throw new System.Text.Json.JsonException("Not JSON"), "Looking up"));
        Assert.Null(await EndpointHelper.OrNullOnFailure<string>(() => throw new BrokenCircuitException("Left alone for a while"), "Looking up"));
        // Anything else is a bug, not a source that is down
        await Assert.ThrowsAsync<InvalidOperationException>(() => EndpointHelper.OrNullOnFailure<string>(() => throw new InvalidOperationException("A bug"), "Looking up"));
    }

    [Fact]
    public async Task OrNullOnFailure_RequestWasAborted_ThrowsInsteadOfTakingItForAFailedSource()
    {
        using CancellationTokenSource aborted = new();
        await aborted.CancelAsync();

        await Assert.ThrowsAsync<TaskCanceledException>(() => EndpointHelper.OrNullOnFailure<string>(() => throw new TaskCanceledException("Aborted"), "Looking up", aborted.Token));
    }

    [Fact]
    public void SourceDataUnavailable_IsABadGatewayThatNamesTheItemAndTheSources()
    {
        ProblemHttpResult problem = Assert.IsType<ProblemHttpResult>(
            EndpointHelper.SourceDataUnavailable("movie", "IMDB or the TMDB", "tt0113277", (null, "TMDB details"), ("there", "TMDB credits")));

        Assert.Equal(StatusCodes.Status502BadGateway, problem.StatusCode);
        Assert.Equal("The movie was found, but some of its details could not be loaded from IMDB or the TMDB.", problem.ProblemDetails.Detail);
    }
}
