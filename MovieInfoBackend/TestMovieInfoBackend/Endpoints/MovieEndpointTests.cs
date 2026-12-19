using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Http.HttpResults;
using MovieInfoBackend;
using MovieInfoBackend.Endpoints;
using MovieInfoBackend.Helpers;
using MovieInfoBackend.ViewModels;

namespace TestMovieInfoBackend.Endpoints;

public class MovieEndpointTests : EndpointTests
{
    private const string MovieUrl = $"/api/movie?imdbId={StubSources.MovieImdbId}";
    private const string MovieCacheKey = MovieEndpoint.CachePrefix + StubSources.MovieImdbId;

    [Fact]
    public async Task Movie_ByImdbId_IsPutTogetherFromEverySource_AndKeptByTheBrowser()
    {
        // Arrange
        using HttpClient client = await App.LogIn();

        // Act
        using HttpResponseMessage response = await client.GetAsync(MovieUrl);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement movie = await ReadJson(response);
        Assert.Equal(StubSources.MovieImdbId, movie.GetProperty("imdbId").GetString());
        Assert.Equal("Example Movie", movie.GetProperty("title").GetString());  // from the IMDB suggestion
        Assert.False(string.IsNullOrEmpty(movie.GetProperty("imdbRating").GetString()));  // from the OMDB
        Assert.False(string.IsNullOrEmpty(movie.GetProperty("tmdbGenres").GetString()));  // from the TMDB
        Assert.Equal("https://en.wikipedia.org/wiki/Am%C3%A9lie", movie.GetProperty("wikipediaLink").GetString());  // from Wikidata
        Assert.False(string.IsNullOrEmpty(movie.GetProperty("wikipediaPlot").GetString()));  // from Wikipedia
        Assert.Equal(JsonValueKind.Array, movie.GetProperty("oscars").ValueKind);  // from the Academy Awards dataset
        Assert.NotEqual(0, movie.GetProperty("aspectRatios").GetArrayLength());  // from Wikidata
        AssertKeptByBrowser(ProgramConfig.BrowserCacheTimeForDetails, response);
        Assert.IsType<JsonHttpResult<MovieViewModel>>(Cached(MovieCacheKey));
    }

    [Fact]
    public async Task Movie_AskedForAgain_IsAnsweredFromTheCache()
    {
        // Arrange
        using HttpClient client = await App.LogIn();
        using HttpResponseMessage first = await client.GetAsync(MovieUrl);
        int requestsForFirst = App.Sources.Requests.Count;

        // Act
        using HttpResponseMessage second = await client.GetAsync(MovieUrl);

        // Assert
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(await first.Content.ReadAsStringAsync(), await second.Content.ReadAsStringAsync());
        Assert.Equal(requestsForFirst, App.Sources.Requests.Count);
    }

    [Fact]
    public async Task Movie_ByTmdbId_IsTheMovieWithTheImdbIdTheTmdbHasForIt()
    {
        // Arrange
        using HttpClient client = await App.LogIn();

        // Act
        using HttpResponseMessage response = await client.GetAsync($"/api/movie?tmdbId={StubSources.MovieTmdbId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(StubSources.MovieImdbId, (await ReadJson(response)).GetProperty("imdbId").GetString());
        Assert.Contains(App.Sources.RequestsTo(StubSources.Tmdb), uri => uri.AbsolutePath == "/3/movie/278/external_ids");
        Assert.DoesNotContain(App.Sources.RequestsTo(StubSources.Tmdb), uri => uri.AbsolutePath.StartsWith("/3/find/", StringComparison.Ordinal));
    }

    // The bug this guards against: the TMDB details of the movie with the TMDB ID, cached for everyone as the movie
    // with the IMDB ID
    [Fact]
    public async Task Movie_ImdbIdWithAnotherMoviesTmdbId_IsTheMovieWithTheImdbId()
    {
        // Arrange
        using HttpClient client = await App.LogIn();

        // Act
        using HttpResponseMessage response = await client.GetAsync($"{MovieUrl}&tmdbId=238");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(StubSources.MovieImdbId, (await ReadJson(response)).GetProperty("imdbId").GetString());
        // The TMDB was asked which movie has the IMDB ID, and only ever for that movie
        Assert.Contains(App.Sources.RequestsTo(StubSources.Tmdb), uri => uri.AbsolutePath == $"/3/find/{StubSources.MovieImdbId}");
        Assert.Contains(App.Sources.RequestsTo(StubSources.Tmdb), uri => uri.AbsolutePath == "/3/movie/278");
        Assert.DoesNotContain(App.Sources.RequestsTo(StubSources.Tmdb), uri => uri.AbsolutePath.Contains("238"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("tt")]
    [InlineData("0000001")]
    [InlineData("tt0000001x")]
    [InlineData("tt0000001%0A")]  // a line break
    [InlineData("nm9000000")]  // a person's ID
    [InlineData("tt0000001%22%20.%20%3Fs%20%3Fp%20%3Fo")]  // more of a Wikidata query
    public async Task Movie_ImdbIdThatIsNotOne_IsABadRequest_AndNoSourceIsAsked(string imdbId)
    {
        // Arrange
        using HttpClient client = await App.LogIn();

        // Act
        using HttpResponseMessage response = await client.GetAsync($"/api/movie?imdbId={imdbId}");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("imdbId must be an IMDB ID: 'tt' followed by digits.", (await ReadJson(response)).GetString());
        Assert.Empty(App.Sources.Requests);
    }

    [Fact]
    public async Task Movie_NoId_IsABadRequest()
    {
        // Arrange
        using HttpClient client = await App.LogIn();

        // Act
        using HttpResponseMessage response = await client.GetAsync("/api/movie");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Either imdbId or tmdbId must be provided.", (await ReadJson(response)).GetString());
    }

    [Theory]
    [InlineData("imdbId=tt7654321", "Movie for search 'tt7654321' was not found in the TMDB.")]
    [InlineData("tmdbId=999", "Movie with TMDB ID '999' was not found in the TMDB, or has no IMDB ID.")]
    public async Task Movie_NotKnownToTheTmdb_IsNotFound(string query, string expectedMessage)
    {
        // Arrange
        using HttpClient client = await App.LogIn();

        // Act
        using HttpResponseMessage response = await client.GetAsync($"/api/movie?{query}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(expectedMessage, (await ReadJson(response)).GetString());
        AssertNotKeptByBrowser(response);
    }

    // The extras: the movie is shown without them, but that answer is not kept as if it were all there is.
    // (Statuses that the app does not try again for, so that the tests don't wait for its retries.)
    [Theory]
    [InlineData(StubSources.Omdb, HttpStatusCode.Unauthorized, "imdbRating")]
    [InlineData(StubSources.Wikidata, HttpStatusCode.TooManyRequests, "aspectRatios")]
    [InlineData(StubSources.Wikipedia, HttpStatusCode.Forbidden, "wikipediaPlot")]
    [InlineData(StubSources.Oscars, HttpStatusCode.Forbidden, "oscars")]
    public async Task Movie_SourceOfAnExtraFails_IsTheMovieWithoutIt_AndNotKept(string source, HttpStatusCode statusCode, string missing)
    {
        // Arrange
        using HttpClient client = await App.LogIn();
        App.Sources.Answer(source, statusCode);

        // Act
        using HttpResponseMessage response = await client.GetAsync(MovieUrl);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement movie = await ReadJson(response);
        Assert.Equal("Example Movie", movie.GetProperty("title").GetString());
        Assert.True(movie.GetProperty(missing).ValueKind is JsonValueKind.Null || movie.GetProperty(missing).GetString() == "");
        AssertNotKeptByBrowser(response);
        Assert.IsType<IncompleteResult>(Cached(MovieCacheKey));  // which is cached for a couple of minutes only (see EndpointHelper.CacheJson)
    }

    [Fact]
    public async Task Movie_SourceOfAnExtraDoesNotAnswer_IsTheMovieWithoutIt_AndNotKept()
    {
        // Arrange
        using HttpClient client = await App.LogIn();
        App.Sources.Throw(StubSources.Omdb, new TaskCanceledException("Request timed out"));

        // Act
        using HttpResponseMessage response = await client.GetAsync(MovieUrl);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertNotKeptByBrowser(response);
        Assert.IsType<IncompleteResult>(Cached(MovieCacheKey));
    }

    // What there is no movie page without. A source that fails is not a movie that doesn't exist (404), nor a bug (500).
    [Theory]
    [InlineData(StubSources.Tmdb, HttpStatusCode.Unauthorized)]  // what the TMDB answers without a valid token
    [InlineData(StubSources.Tmdb, HttpStatusCode.TooManyRequests)]
    [InlineData(StubSources.Imdb, HttpStatusCode.Forbidden)]
    public async Task Movie_SourceItNeedsFails_IsABadGateway_AndTriedAgainTheNextTime(string source, HttpStatusCode statusCode)
    {
        // Arrange
        using HttpClient client = await App.LogIn();
        App.Sources.Answer(source, statusCode);

        // Act
        using HttpResponseMessage failed = await client.GetAsync(MovieUrl);
        App.Sources.Restore(source);
        using HttpResponseMessage restored = await client.GetAsync(MovieUrl);

        // Assert
        Assert.Equal("The movie could not be loaded, because one of the sites its data comes from is not available. Please try again later.",
            await AssertProblem(HttpStatusCode.BadGateway, failed));
        AssertNotKeptByBrowser(failed);
        Assert.Equal(HttpStatusCode.OK, restored.StatusCode);
    }

    [Fact]
    public async Task Movie_SourceItNeedsDoesNotAnswer_IsABadGateway()
    {
        // Arrange
        using HttpClient client = await App.LogIn();
        App.Sources.Throw(StubSources.Tmdb, new TaskCanceledException("Request timed out"));

        // Act
        using HttpResponseMessage response = await client.GetAsync(MovieUrl);

        // Assert
        await AssertProblem(HttpStatusCode.BadGateway, response);
        Assert.Null(Cached(MovieCacheKey));
    }

    // A caller that goes away (a closed tab, a search that was typed on) takes its lookups with it
    [Fact]
    public async Task Movie_CallerGoesAway_EndsTheCallsToTheSources_AndCachesNothing()
    {
        // Arrange
        using HttpClient client = await App.LogIn();
        (Task called, Task givenUp) = App.Sources.Hang(StubSources.Tmdb);
        using CancellationTokenSource goesAway = new();

        // Act
        Task<HttpResponseMessage> request = client.GetAsync(MovieUrl, goesAway.Token);
        await called.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        await goesAway.CancelAsync();

        // Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => request);
        await givenUp.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        Assert.Null(Cached(MovieCacheKey));
    }
}
