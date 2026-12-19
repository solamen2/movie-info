using System.Net;
using System.Text.Json;

namespace TestMovieInfoBackend.Endpoints;

public class SuggestionEndpointTests : EndpointTests
{
    private const string SearchUrl = "/api/search?searchQuery=example";

    [Fact]
    public async Task Search_Found_ListsTheTitlesAndPeople_AndIsAnsweredFromTheCacheTheNextTime()
    {
        // Arrange
        using HttpClient client = await App.LogIn();

        // Act
        using HttpResponseMessage response = await client.GetAsync(SearchUrl);
        using HttpResponseMessage again = await client.GetAsync(SearchUrl);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement suggestions = await ReadJson(response);
        Assert.Contains(suggestions.EnumerateArray(), suggestion => suggestion.GetProperty("itemID").GetString() == StubSources.MovieImdbId);
        Assert.Contains(suggestions.EnumerateArray(), suggestion => suggestion.GetProperty("itemID").GetString() == StubSources.PersonImdbId);
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        Assert.Single(App.Sources.Requests);
    }

    [Fact]
    public async Task Search_NothingFound_IsAnEmptyList()
    {
        // Arrange
        using HttpClient client = await App.LogIn();
        App.Sources.Answer(StubSources.Imdb, HttpStatusCode.OK, TestFiles.Read("SuggestionHttpClientErrorResponse1.json"));

        // Act
        using HttpResponseMessage response = await client.GetAsync(SearchUrl);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(0, (await ReadJson(response)).GetArrayLength());
    }

    // IMDB failing used to be answered as IMDB finding nothing
    [Fact]
    public async Task Search_ImdbFails_IsABadGateway_AndTriedAgainTheNextTime()
    {
        // Arrange
        using HttpClient client = await App.LogIn();
        App.Sources.Answer(StubSources.Imdb, HttpStatusCode.Forbidden);

        // Act
        using HttpResponseMessage failed = await client.GetAsync(SearchUrl);
        App.Sources.Restore(StubSources.Imdb);
        using HttpResponseMessage restored = await client.GetAsync(SearchUrl);

        // Assert
        Assert.Equal("The search could not be loaded, because one of the sites its data comes from is not available. Please try again later.",
            await AssertProblem(HttpStatusCode.BadGateway, failed));
        Assert.Equal(HttpStatusCode.OK, restored.StatusCode);
        Assert.NotEqual(0, (await ReadJson(restored)).GetArrayLength());
    }

    [Fact]
    public async Task Search_ImdbDoesNotAnswer_IsABadGateway()
    {
        // Arrange
        using HttpClient client = await App.LogIn();
        App.Sources.Throw(StubSources.Imdb, new TaskCanceledException("Request timed out"));

        // Act
        using HttpResponseMessage response = await client.GetAsync(SearchUrl);

        // Assert
        await AssertProblem(HttpStatusCode.BadGateway, response);
    }

    [Fact]
    public async Task Search_WithoutAQuery_IsABadRequest()
    {
        // Arrange
        using HttpClient client = await App.LogIn();

        // Act
        using HttpResponseMessage response = await client.GetAsync("/api/search");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(App.Sources.Requests);
    }
}
