using System.Net;
using System.Text;
using System.Text.Json;

namespace TestMovieInfoBackend.Endpoints;

// Logging in (the identity API's route), logging out and asking who is logged in (AuthEndpoint)
public class AuthEndpointTests : EndpointTests
{
    [Theory]
    [InlineData("?useCookies=true")]
    [InlineData("?useSessionCookies=true")]
    public async Task Login_ForACookie_SetsAnHttpOnlyCookieForThisSiteOnly(string query)
    {
        // Arrange
        string email = await App.AddUser(isSearchUser: true);
        using HttpClient client = App.CreateSiteClient();

        // Act
        using HttpResponseMessage response = await TestApp.LogIn(client, email, query);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
    }

    // The identity API logs in with a token unless asked for a cookie, which this app has not set up: it was a 500
    [Theory]
    [InlineData("")]
    [InlineData("?useCookies=false")]
    [InlineData("?useSessionCookies=false")]
    public async Task Login_NotForACookie_IsABadRequestThatSaysWhatToAskFor(string query)
    {
        // Arrange
        string email = await App.AddUser(isSearchUser: true);
        using HttpClient client = App.CreateSiteClient();

        // Act
        using HttpResponseMessage response = await TestApp.LogIn(client, email, query);

        // Assert
        Assert.Equal("This app logs in with a cookie only: call /api/login?useCookies=true.", await AssertProblem(HttpStatusCode.BadRequest, response));
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task Login_WrongPassword_IsUnauthorized()
    {
        // Arrange
        string email = await App.AddUser(isSearchUser: true);
        using HttpClient client = App.CreateSiteClient();

        // Act
        using HttpResponseMessage response = await TestApp.LogIn(client, email, password: "Not-the-password-1");
        using HttpResponseMessage session = await client.GetAsync("/api/session");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
        Assert.Equal(HttpStatusCode.Unauthorized, session.StatusCode);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]  // An account that is not enabled for searching is logged in all the same
    public async Task Session_LoggedIn_IsTheUsersEmailAddress_AndNeverKept(bool isSearchUser)
    {
        // Arrange
        string email = await App.AddUser(isSearchUser);
        using HttpClient client = App.CreateSiteClient();
        using HttpResponseMessage login = await TestApp.LogIn(client, email);

        // Act
        using HttpResponseMessage response = await client.GetAsync("/api/session");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement session = await ReadJson(response);
        Assert.Equal(email, session.GetProperty("email").GetString());
        Assert.Single(session.EnumerateObject());
        Assert.NotNull(response.Headers.CacheControl);
        Assert.True(response.Headers.CacheControl.NoStore);
        Assert.Empty(App.Sources.Requests);
    }

    [Fact]
    public async Task Session_NotLoggedIn_IsUnauthorized()
    {
        // Arrange
        using HttpClient client = App.CreateSiteClient();

        // Act
        using HttpResponseMessage response = await client.GetAsync("/api/session");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Null(response.Headers.Location);
    }

    [Fact]
    public async Task Logout_WithAJsonBody_EndsTheSession()
    {
        // Arrange
        using HttpClient client = await App.LogIn();

        // Act
        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/logout", new { });
        using HttpResponseMessage session = await client.GetAsync("/api/session");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, session.StatusCode);
    }

    // What a form on another site could send: no JSON, so the user stays logged in (see AuthEndpoint)
    [Fact]
    public async Task Logout_WithoutAJsonBody_IsRefused_AndTheSessionGoesOn()
    {
        // Arrange
        using HttpClient client = await App.LogIn();

        // Act
        using FormUrlEncodedContent form = new([]);
        using HttpResponseMessage asForm = await client.PostAsync("/api/logout", form);
        using HttpResponseMessage withoutBody = await client.PostAsync("/api/logout", null);
        using StringContent nullJson = new("null", Encoding.UTF8, "application/json");
        using HttpResponseMessage withNullJson = await client.PostAsync("/api/logout", nullJson);
        using HttpResponseMessage session = await client.GetAsync("/api/session");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, asForm.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, withoutBody.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, withNullJson.StatusCode);
        Assert.Equal(HttpStatusCode.OK, session.StatusCode);
    }
}
