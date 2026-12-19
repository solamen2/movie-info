using System.Net;
using System.Text.Json;
using MovieInfoBackend;
using MovieInfoBackend.Endpoints;
using MovieInfoBackend.Helpers;

namespace TestMovieInfoBackend.Endpoints;

public class TvSeriesEndpointTests : EndpointTests
{
    private const string TvSeriesUrl = $"/api/tvseries?imdbId={StubSources.TvSeriesImdbId}";

    [Theory]
    [InlineData($"imdbId={StubSources.TvSeriesImdbId}")]
    [InlineData("tmdbId=95")]
    [InlineData($"imdbId={StubSources.TvSeriesImdbId}&tmdbId=1396")]  // another series' TMDB ID, which is not used
    public async Task TvSeries_ByEitherId_IsPutTogetherFromEverySource_AndKeptByTheBrowser(string query)
    {
        // Arrange
        using HttpClient client = await App.LogIn();

        // Act
        using HttpResponseMessage response = await client.GetAsync($"/api/tvseries?{query}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement tvSeries = await ReadJson(response);
        Assert.Equal(StubSources.TvSeriesImdbId, tvSeries.GetProperty("imdbId").GetString());
        Assert.Equal("https://en.wikipedia.org/wiki/Am%C3%A9lie", tvSeries.GetProperty("wikipediaLink").GetString());  // from Wikidata
        Assert.NotEqual(0, tvSeries.GetProperty("aspectRatios").GetArrayLength());  // from Wikidata
        AssertKeptByBrowser(ProgramConfig.BrowserCacheTimeForDetails, response);
        Assert.DoesNotContain(App.Sources.RequestsTo(StubSources.Tmdb), uri => uri.AbsolutePath.StartsWith("/3/tv/1396", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("")]
    [InlineData("95")]
    [InlineData("nm9000000")]  // a person's ID
    public async Task TvSeries_ImdbIdThatIsNotATitles_IsABadRequest_AndNoSourceIsAsked(string imdbId)
    {
        // Arrange
        using HttpClient client = await App.LogIn();

        // Act
        using HttpResponseMessage response = await client.GetAsync($"/api/tvseries?imdbId={imdbId}");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("imdbId must be an IMDB ID: 'tt' followed by digits.", (await ReadJson(response)).GetString());
        Assert.Empty(App.Sources.Requests);
    }

    [Fact]
    public async Task TvSeries_NotKnownToTheTmdb_IsNotFound()
    {
        // Arrange
        using HttpClient client = await App.LogIn();

        // Act
        using HttpResponseMessage response = await client.GetAsync("/api/tvseries?imdbId=tt7654321");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("TV series for search 'tt7654321' was not found in the TMDB.", (await ReadJson(response)).GetString());
    }

    [Fact]
    public async Task TvSeries_SourceOfAnExtraFails_IsTheSeriesWithoutIt_AndNotKept()
    {
        // Arrange
        using HttpClient client = await App.LogIn();
        App.Sources.Answer(StubSources.Omdb, HttpStatusCode.Unauthorized);

        // Act
        using HttpResponseMessage response = await client.GetAsync(TvSeriesUrl);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertNotKeptByBrowser(response);
        Assert.IsType<IncompleteResult>(Cached(TvSeriesEndpoint.CachePrefix + StubSources.TvSeriesImdbId));
    }

    [Fact]
    public async Task TvSeries_SourceItNeedsFails_IsABadGateway()
    {
        // Arrange
        using HttpClient client = await App.LogIn();
        App.Sources.Answer(StubSources.Tmdb, HttpStatusCode.Unauthorized);

        // Act
        using HttpResponseMessage response = await client.GetAsync(TvSeriesUrl);

        // Assert
        Assert.Equal("The TV series could not be loaded, because one of the sites its data comes from is not available. Please try again later.",
            await AssertProblem(HttpStatusCode.BadGateway, response));
    }
}
