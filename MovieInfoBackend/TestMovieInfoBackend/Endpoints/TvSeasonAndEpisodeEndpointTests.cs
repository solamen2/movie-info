using System.Net;
using System.Text.Json;
using MovieInfoBackend;

namespace TestMovieInfoBackend.Endpoints;

// Both are looked up by the TMDB's ID of the series, as the frontend only ever opens them from a series' page
public class TvSeasonAndEpisodeEndpointTests : EndpointTests
{
    private const string TvSeasonUrl = "/api/tvseason?tmdbTvSeriesId=95&seasonNumber=6";
    private const string TvEpisodeUrl = "/api/tvepisode?tmdbTvSeriesId=95&seasonNumber=6&episodeNumber=7";

    [Fact]
    public async Task TvSeason_Known_IsTheSeasonFromTheTmdb_AndKeptByTheBrowser()
    {
        // Arrange
        using HttpClient client = await App.LogIn();

        // Act
        using HttpResponseMessage response = await client.GetAsync(TvSeasonUrl);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement tvSeason = await ReadJson(response);
        Assert.Equal(StubSources.SeasonNumber, tvSeason.GetProperty("seasonNumber").GetInt32());
        Assert.NotEqual(0, tvSeason.GetProperty("episodes").GetArrayLength());
        AssertKeptByBrowser(ProgramConfig.BrowserCacheTimeForDetails, response);
    }

    [Fact]
    public async Task TvEpisode_Known_IsTheEpisodeFromTheTmdbAndTheOmdb_AndKeptByTheBrowser()
    {
        // Arrange
        using HttpClient client = await App.LogIn();

        // Act
        using HttpResponseMessage response = await client.GetAsync(TvEpisodeUrl);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement tvEpisode = await ReadJson(response);
        Assert.Equal(StubSources.EpisodeNumber, tvEpisode.GetProperty("episodeNumber").GetInt32());  // from the TMDB
        Assert.Equal(StubSources.EpisodeImdbId, tvEpisode.GetProperty("imdbId").GetString());  // from the OMDB
        AssertKeptByBrowser(ProgramConfig.BrowserCacheTimeForDetails, response);
    }

    [Theory]
    [InlineData("/api/tvseason?tmdbTvSeriesId=95&seasonNumber=99")]
    [InlineData("/api/tvepisode?tmdbTvSeriesId=95&seasonNumber=6&episodeNumber=99")]
    public async Task TvSeasonAndEpisode_NotKnownToTheTmdb_AreNotFound(string url)
    {
        // Arrange
        using HttpClient client = await App.LogIn();

        // Act
        using HttpResponseMessage response = await client.GetAsync(url);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.EndsWith("was not found in the TMDB.", (await ReadJson(response)).GetString());
    }

    // The TMDB failing used to be answered as the season or episode not being found
    [Theory]
    [InlineData(TvSeasonUrl, "TV season")]
    [InlineData(TvEpisodeUrl, "TV episode")]
    public async Task TvSeasonAndEpisode_TmdbFails_AreABadGateway(string url, string what)
    {
        // Arrange
        using HttpClient client = await App.LogIn();
        App.Sources.Answer(StubSources.Tmdb, HttpStatusCode.Unauthorized);

        // Act
        using HttpResponseMessage response = await client.GetAsync(url);

        // Assert
        Assert.Equal($"The {what} could not be loaded, because one of the sites its data comes from is not available. Please try again later.",
            await AssertProblem(HttpStatusCode.BadGateway, response));
    }

    [Fact]
    public async Task TvEpisode_OmdbFails_IsTheEpisodeWithoutItsData_AndNotKept()
    {
        // Arrange
        using HttpClient client = await App.LogIn();
        App.Sources.Answer(StubSources.Omdb, HttpStatusCode.Unauthorized);

        // Act
        using HttpResponseMessage response = await client.GetAsync(TvEpisodeUrl);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(StubSources.EpisodeNumber, (await ReadJson(response)).GetProperty("episodeNumber").GetInt32());
        AssertNotKeptByBrowser(response);
    }

    [Theory]
    [InlineData("/api/tvseason?tmdbTvSeriesId=abc&seasonNumber=6")]
    [InlineData("/api/tvseason?tmdbTvSeriesId=95")]
    [InlineData("/api/tvepisode?tmdbTvSeriesId=95&seasonNumber=6")]
    public async Task TvSeasonAndEpisode_WithoutTheirNumbers_AreABadRequest(string url)
    {
        // Arrange
        using HttpClient client = await App.LogIn();

        // Act
        using HttpResponseMessage response = await client.GetAsync(url);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(App.Sources.Requests);
    }
}
