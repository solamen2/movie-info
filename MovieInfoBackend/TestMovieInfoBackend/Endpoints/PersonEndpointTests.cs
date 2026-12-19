using System.Net;
using System.Text.Json;
using MovieInfoBackend;
using MovieInfoBackend.Endpoints;
using MovieInfoBackend.Helpers;

namespace TestMovieInfoBackend.Endpoints;

public class PersonEndpointTests : EndpointTests
{
    private const string PersonUrl = $"/api/person?imdbId={StubSources.PersonImdbId}";

    [Theory]
    [InlineData($"imdbId={StubSources.PersonImdbId}")]
    [InlineData("tmdbId=11863")]
    [InlineData($"imdbId={StubSources.PersonImdbId}&tmdbId=31")]  // someone else's TMDB ID, which is not used
    public async Task Person_ByEitherId_IsPutTogetherFromEverySource_AndKeptByTheBrowser(string query)
    {
        // Arrange
        using HttpClient client = await App.LogIn();

        // Act
        using HttpResponseMessage response = await client.GetAsync($"/api/person?{query}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement person = await ReadJson(response);
        Assert.Equal(StubSources.PersonImdbId, person.GetProperty("imdbId").GetString());
        Assert.Equal("Example Smith", person.GetProperty("name").GetString());  // from the IMDB suggestion
        Assert.NotEqual(0, person.GetProperty("movieCastCredits").GetArrayLength());  // from the TMDB
        Assert.Equal("https://en.wikipedia.org/wiki/Am%C3%A9lie", person.GetProperty("wikipediaLink").GetString());  // from Wikidata
        Assert.Equal(JsonValueKind.Array, person.GetProperty("oscars").ValueKind);  // from the Academy Awards dataset
        AssertKeptByBrowser(ProgramConfig.BrowserCacheTimeForDetails, response);
        Assert.DoesNotContain(App.Sources.RequestsTo(StubSources.Tmdb), uri => uri.AbsolutePath.StartsWith("/3/person/31", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("")]
    [InlineData("nm")]
    [InlineData("9000000")]
    [InlineData("tt0000001")]  // a title's ID
    public async Task Person_ImdbIdThatIsNotAPersons_IsABadRequest_AndNoSourceIsAsked(string imdbId)
    {
        // Arrange
        using HttpClient client = await App.LogIn();

        // Act
        using HttpResponseMessage response = await client.GetAsync($"/api/person?imdbId={imdbId}");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("imdbId must be an IMDB ID: 'nm' followed by digits.", (await ReadJson(response)).GetString());
        Assert.Empty(App.Sources.Requests);
    }

    [Fact]
    public async Task Person_NotKnownToTheTmdb_IsNotFound()
    {
        // Arrange
        using HttpClient client = await App.LogIn();

        // Act
        using HttpResponseMessage response = await client.GetAsync("/api/person?imdbId=nm7654321");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Person for search 'nm7654321' was not found in the TMDB.", (await ReadJson(response)).GetString());
    }

    [Fact]
    public async Task Person_SourceOfAnExtraFails_IsThePersonWithoutIt_AndNotKept()
    {
        // Arrange
        using HttpClient client = await App.LogIn();
        App.Sources.Answer(StubSources.Oscars, HttpStatusCode.Forbidden);

        // Act
        using HttpResponseMessage response = await client.GetAsync(PersonUrl);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(JsonValueKind.Null, (await ReadJson(response)).GetProperty("oscars").ValueKind);
        AssertNotKeptByBrowser(response);
        Assert.IsType<IncompleteResult>(Cached(PersonEndpoint.CachePrefix + StubSources.PersonImdbId));
    }

    [Fact]
    public async Task Person_SourceItNeedsFails_IsABadGateway()
    {
        // Arrange
        using HttpClient client = await App.LogIn();
        App.Sources.Answer(StubSources.Tmdb, HttpStatusCode.Unauthorized);

        // Act
        using HttpResponseMessage response = await client.GetAsync(PersonUrl);

        // Assert
        Assert.Equal("The person could not be loaded, because one of the sites its data comes from is not available. Please try again later.",
            await AssertProblem(HttpStatusCode.BadGateway, response));
    }
}
