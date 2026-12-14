using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Caching.Memory;
using MovieInfoBackend.Helpers;

namespace TestMovieInfoBackend.Helpers;

public class EndpointHelperTests
{
    [Fact]
    public void CacheJson_ReturnsTheAnswerItCached()
    {
        IMemoryCache cache = MockHttp.Cache();

        IResult result = cache.CacheJson("key", new[] { 1, 2 });

        Assert.IsType<JsonHttpResult<int[]>>(result);
        Assert.True(cache.TryGetValue("key", out IResult? cached));
        Assert.Same(result, cached);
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
        // Anything else is a bug, not a source that is down
        await Assert.ThrowsAsync<InvalidOperationException>(() => EndpointHelper.OrNullOnFailure<string>(() => throw new InvalidOperationException("A bug"), "Looking up"));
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
