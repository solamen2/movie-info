using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;

namespace TestMovieInfoBackend.Endpoints;

// What the tests of the endpoints have in common: an app of their own (see TestApp), and what they check of an answer
public abstract class EndpointTests : IDisposable
{
    protected TestApp App { get; } = new();

    public void Dispose()
    {
        App.Dispose();
        GC.SuppressFinalize(this);
    }

    protected static async Task<JsonElement> ReadJson(HttpResponseMessage response)
    {
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        using JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        return document.RootElement.Clone();
    }

    // The answer is the given error, as problem details JSON, whose message (which the frontend shows) is returned
    protected static async Task<string?> AssertProblem(HttpStatusCode statusCode, HttpResponseMessage response)
    {
        Assert.Equal(statusCode, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((int)statusCode, document.RootElement.GetProperty("status").GetInt32());

        return document.RootElement.GetProperty("detail").GetString();
    }

    // The browser is told that it may keep the answer for that long, for this user only
    protected static void AssertKeptByBrowser(TimeSpan time, HttpResponseMessage response)
    {
        Assert.NotNull(response.Headers.CacheControl);
        Assert.True(response.Headers.CacheControl.Private);
        Assert.Equal(time, response.Headers.CacheControl.MaxAge);
    }

    protected static void AssertNotKeptByBrowser(HttpResponseMessage response)
    {
        Assert.Null(response.Headers.CacheControl);
    }

    // What the app has cached under the key, or null
    protected IResult? Cached(string cacheKey)
    {
        return App.Services.GetRequiredService<IMemoryCache>().TryGetValue(cacheKey, out IResult? cached) ? cached : null;
    }
}
