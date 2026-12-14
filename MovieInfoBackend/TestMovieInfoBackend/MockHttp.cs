using System.Net;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Moq.Protected;

namespace TestMovieInfoBackend;

// Stand-ins for what the app's HTTP clients are built with, so that no test calls another site
public static class MockHttp
{
    // An HttpClient whose every request gets the given answer
    public static HttpClient Client(HttpStatusCode statusCode, string content)
    {
        return Client(handler => handler.ReturnsAsync(() => new HttpResponseMessage { StatusCode = statusCode, Content = new StringContent(content) }));
    }

    // An HttpClient whose every request fails with the given exception (a timeout, say)
    public static HttpClient ThrowingClient(Exception exception)
    {
        return Client(handler => handler.ThrowsAsync(exception));
    }

    // An empty cache of the app's kind (its singleton IMemoryCache)
    public static IMemoryCache Cache()
    {
        ServiceCollection services = new();
        services.AddMemoryCache();
        return services.BuildServiceProvider().GetRequiredService<IMemoryCache>();
    }

    private static HttpClient Client(Action<Moq.Language.Flow.ISetup<HttpMessageHandler, Task<HttpResponseMessage>>> answer)
    {
        Mock<HttpMessageHandler> httpMessageHandlerMock = new();
        answer(httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()));

        return new HttpClient(httpMessageHandlerMock.Object);
    }
}
