using System.Net;

namespace TestMovieInfoBackend.Endpoints;

// Who gets to call the API, and what there is to call (set up in Program.cs)
public class ApiAccessTests : EndpointTests
{
    // Every API that gets its data from the sites the app uses
    public static TheoryData<string> SearchApis =>
    [
        "/api/search?searchQuery=example",
        $"/api/movie?imdbId={StubSources.MovieImdbId}",
        $"/api/person?imdbId={StubSources.PersonImdbId}",
        $"/api/tvseries?imdbId={StubSources.TvSeriesImdbId}",
        "/api/tvseason?tmdbTvSeriesId=95&seasonNumber=6",
        "/api/tvepisode?tmdbTvSeriesId=95&seasonNumber=6&episodeNumber=7",
        "/api/oscars",
        "/api/inflation",
        "/api/aspectratios",
    ];

    [Theory]
    [MemberData(nameof(SearchApis))]
    public async Task SearchApi_NotLoggedIn_IsUnauthorized_AndNoSourceIsAsked(string url)
    {
        // Arrange
        using HttpClient client = App.CreateSiteClient();

        // Act
        using HttpResponseMessage response = await client.GetAsync(url);

        // Assert (the status alone, not a redirect to a login page: see ConfigureApplicationCookie in Program.cs)
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Null(response.Headers.Location);
        Assert.Empty(App.Sources.Requests);
    }

    [Theory]
    [MemberData(nameof(SearchApis))]
    public async Task SearchApi_LoggedInButNotEnabledForSearching_IsForbidden_AndNoSourceIsAsked(string url)
    {
        // Arrange
        using HttpClient client = await App.LogIn(isSearchUser: false);

        // Act
        using HttpResponseMessage response = await client.GetAsync(url);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Null(response.Headers.Location);
        Assert.Empty(App.Sources.Requests);
    }

    [Theory]
    [MemberData(nameof(SearchApis))]
    public async Task SearchApi_LoggedInAndEnabledForSearching_IsAnswered(string url)
    {
        // Arrange
        using HttpClient client = await App.LogIn();

        // Act
        using HttpResponseMessage response = await client.GetAsync(url);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // Without a route of its own an address gets the frontend's page (see below), which is no answer for an API
    [Theory]
    [InlineData("GET", "/api")]
    [InlineData("GET", "/api/")]
    [InlineData("GET", "/api/nosuchapi")]
    [InlineData("GET", "/api/movie/tt0000001")]
    [InlineData("GET", "/API/NoSuchApi?imdbId=tt0000001")]
    [InlineData("POST", "/api/nosuchapi")]
    [InlineData("PUT", "/api/movie")]
    [InlineData("DELETE", "/api/nosuchapi")]
    [InlineData("PATCH", "/api/nosuchapi")]
    [InlineData("GET", "/api/logout")]  // an API, but not by this method
    [InlineData("POST", "/api/session")]
    public async Task UnknownApi_IsNotFound_AndNotTheFrontendsPage(string method, string url)
    {
        // Arrange (logged in or not makes no difference)
        using HttpClient anonymousClient = App.CreateSiteClient();
        using HttpClient client = await App.LogIn();

        foreach (HttpClient caller in new[] { anonymousClient, client })
        {
            // Act
            using HttpRequestMessage request = new(new HttpMethod(method), url);
            using HttpResponseMessage response = await caller.SendAsync(request);

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Empty(await response.Content.ReadAsStringAsync());
        }
    }

    // The identity API's routes that the app does not use (see where MapIdentityApi is called in Program.cs), each
    // called as it expects to be
    [Theory]
    [InlineData("POST", "/api/refresh", """{"refreshToken":"token"}""")]
    [InlineData("POST", "/api/forgotPassword", """{"email":"user1@example.com"}""")]
    [InlineData("POST", "/api/resetPassword", """{"email":"user1@example.com","resetCode":"code","newPassword":"New-password-1"}""")]
    [InlineData("POST", "/api/resendConfirmationEmail", """{"email":"user1@example.com"}""")]
    [InlineData("POST", "/api/manage/2fa", "{}")]
    [InlineData("GET", "/api/manage/info", null)]
    [InlineData("POST", "/api/manage/info", """{"newEmail":"other@example.com"}""")]
    [InlineData("GET", "/api/confirmEmail?userId=1&code=1", null)]
    public async Task IdentityApiRouteNotInUse_IsNotFound(string method, string url, string? body)
    {
        // Arrange
        using HttpClient client = await App.LogIn();

        // Act
        using HttpRequestMessage request = new(new HttpMethod(method), url);
        if (body != null)
        {
            request.Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
        }
        using HttpResponseMessage response = await client.SendAsync(request);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/movie/tt0000001")]
    [InlineData("/apiary")]  // not under /api
    public async Task PageAddress_GetsTheFrontendsPage(string url)
    {
        // Arrange
        using HttpClient client = App.CreateSiteClient();

        // Act
        using HttpResponseMessage response = await client.GetAsync(url);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(TestApp.IndexHtml, await response.Content.ReadAsStringAsync());
        Assert.True(response.Headers.Contains("Content-Security-Policy"));
    }

    // That the app under test is set up as the production site is, and not as a developer's machine
    [Fact]
    public async Task Site_IsOnlyServedUnderItsOwnHostNames_AndOverHttps()
    {
        // Arrange
        using HttpClient otherHostClient = App.CreateClient(new() { BaseAddress = new Uri("https://example.com"), AllowAutoRedirect = false });
        using HttpClient httpClient = App.CreateClient(new() { BaseAddress = new Uri("http://movieinfo.dev"), AllowAutoRedirect = false });
        using HttpClient client = App.CreateSiteClient();

        // Act
        using HttpResponseMessage otherHost = await otherHostClient.GetAsync("/");
        using HttpResponseMessage overHttp = await httpClient.GetAsync("/");
        using HttpResponseMessage site = await client.GetAsync("/");
        using HttpResponseMessage openApi = await client.GetAsync("/openapi/v1.json");
        using HttpResponseMessage apiReference = await client.GetAsync("/scalar/v1");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, otherHost.StatusCode);
        Assert.Equal(HttpStatusCode.TemporaryRedirect, overHttp.StatusCode);
        Assert.Equal(new Uri("https://movieinfo.dev/"), overHttp.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, site.StatusCode);
        Assert.True(site.Headers.Contains("Strict-Transport-Security"));
        // No API reference outside of a developer's machine: its page's address gets the frontend's page, like any other
        Assert.Equal(HttpStatusCode.NotFound, openApi.StatusCode);
        Assert.Equal(TestApp.IndexHtml, await apiReference.Content.ReadAsStringAsync());
    }

    // The host's check calls the app by the machine's address and over HTTP, and needs neither a login nor the database
    [Fact]
    public async Task HealthCheck_AnswersWhateverTheHostNameAndScheme()
    {
        // Arrange
        using HttpClient client = App.CreateClient(new() { BaseAddress = new Uri("http://172.19.0.2:8080"), AllowAutoRedirect = false });

        // Act
        using HttpResponseMessage response = await client.GetAsync("/healthz");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
