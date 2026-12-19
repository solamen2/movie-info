using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using MovieInfoBackend;

namespace TestMovieInfoBackend.Endpoints;

// The lists that are the same for every request: the Oscars, the inflation series and the aspect ratios
public class DatasetEndpointTests : EndpointTests
{
    [Theory]
    [InlineData("/api/oscars", JsonValueKind.Array)]
    [InlineData("/api/inflation", JsonValueKind.Object)]
    [InlineData("/api/aspectratios", JsonValueKind.Array)]
    public async Task Dataset_IsSentWithATag_AndKeptByTheBrowser(string url, JsonValueKind expectedJson)
    {
        // Arrange
        using HttpClient client = await App.LogIn();

        // Act
        using HttpResponseMessage response = await client.GetAsync(url);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(expectedJson, (await ReadJson(response)).ValueKind);
        Assert.NotNull(response.Headers.ETag);
        AssertKeptByBrowser(ProgramConfig.BrowserCacheTimeForLists, response);
    }

    [Theory]
    [InlineData("/api/oscars")]
    [InlineData("/api/inflation")]
    [InlineData("/api/aspectratios")]
    public async Task Dataset_BrowserHasItAlready_IsNotSentAgain(string url)
    {
        // Arrange
        using HttpClient client = await App.LogIn();
        using HttpResponseMessage first = await client.GetAsync(url);
        EntityTagHeaderValue? entityTag = first.Headers.ETag;
        Assert.NotNull(entityTag);
        int requestsForFirst = App.Sources.Requests.Count;

        // Act
        using HttpRequestMessage request = new(HttpMethod.Get, url);
        request.Headers.IfNoneMatch.Add(entityTag);
        using HttpResponseMessage second = await client.SendAsync(request);

        // Assert
        Assert.Equal(HttpStatusCode.NotModified, second.StatusCode);
        Assert.Empty(await second.Content.ReadAsByteArrayAsync());
        Assert.Equal(entityTag, second.Headers.ETag);
        AssertKeptByBrowser(ProgramConfig.BrowserCacheTimeForLists, second);
        Assert.Equal(requestsForFirst, App.Sources.Requests.Count);  // The dataset was not downloaded again either
    }

    [Fact]
    public async Task Dataset_BrowserHasAnOlderOne_IsSentAgain()
    {
        // Arrange
        using HttpClient client = await App.LogIn();

        // Act
        using HttpRequestMessage request = new(HttpMethod.Get, "/api/oscars");
        request.Headers.IfNoneMatch.Add(new EntityTagHeaderValue("\"0123456789ABCDEF0123456789ABCDEF\"", isWeak: true));
        using HttpResponseMessage response = await client.SendAsync(request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotEqual(0, (await ReadJson(response)).GetArrayLength());
    }

    [Fact]
    public async Task Oscars_ListsTheCeremoniesWithTheirCategoriesAndAwards()
    {
        // Arrange
        using HttpClient client = await App.LogIn();

        // Act
        using HttpResponseMessage response = await client.GetAsync("/api/oscars");

        // Assert
        JsonElement year = (await ReadJson(response))[0];
        Assert.NotEqual(0, year.GetProperty("categories").GetArrayLength());
        Assert.Single(App.Sources.RequestsTo(StubSources.Oscars));
    }

    [Theory]
    [InlineData("/api/oscars", StubSources.Oscars, "The Academy Awards data could not be loaded.")]
    [InlineData("/api/inflation", StubSources.Inflation, "The inflation data could not be loaded.")]
    public async Task Dataset_SourceFails_IsUnavailable_AndNotDownloadedAgainRightAway(string url, string source, string expectedMessage)
    {
        // Arrange
        using HttpClient client = await App.LogIn();
        App.Sources.Answer(source, HttpStatusCode.Forbidden);

        // Act
        using HttpResponseMessage first = await client.GetAsync(url);
        int requestsForFirst = App.Sources.Requests.Count;
        using HttpResponseMessage second = await client.GetAsync(url);

        // Assert
        Assert.Equal(expectedMessage, await AssertProblem(HttpStatusCode.ServiceUnavailable, first));
        AssertNotKeptByBrowser(first);
        await AssertProblem(HttpStatusCode.ServiceUnavailable, second);
        Assert.Equal(requestsForFirst, App.Sources.Requests.Count);  // The failure is remembered for a minute (see SharedDataset)
    }
}
