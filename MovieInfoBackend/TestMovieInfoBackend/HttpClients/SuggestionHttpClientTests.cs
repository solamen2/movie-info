using Moq;
using Moq.Protected;
using MovieInfoBackend.DataModels;
using System.Net;

namespace TestMovieInfoBackend.HttpClients;

public class SuggestionHttpClientTests
{
    private readonly string errorResponse1 = TestFiles.Read("SuggestionHttpClientErrorResponse1.json");

    [Theory]
    [InlineData("invalid json")]
    [InlineData("{")]
    [InlineData("}")]
    [InlineData("")]
    [InlineData("   ")]
    public void GetModelFromResponse_InvalidJsonStrings_ThrowsJsonException(string invalidJson)
    {
        // Act & Assert
        Assert.Throws<System.Text.Json.JsonException>(() => SuggestionHttpClient.GetModelFromResponse(invalidJson));
    }

    [Fact]
    public async Task GetSuggestions_NotFound_ReturnsNullSuggestionsResponse()
    {
        // Arrange
        HttpClient httpClient = MockHttp.Client(HttpStatusCode.NotFound, "Not Found");
        SuggestionHttpClient suggestionHttpClient = new(httpClient);

        // Act
        SuggestionsResponseDataModel? suggestionsResponse = await suggestionHttpClient.GetSuggestions("");

        // Assert
        Assert.Null(suggestionsResponse);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task GetSuggestions_HttpError_ThrowsHttpRequestException(HttpStatusCode statusCode)
    {
        // Arrange
        HttpClient httpClient = MockHttp.Client(statusCode, "Not a usable response");
        SuggestionHttpClient suggestionHttpClient = new(httpClient);

        // Act & Assert
        HttpRequestException exception = await Assert.ThrowsAsync<HttpRequestException>(() => suggestionHttpClient.GetSuggestions("test query"));
        Assert.Equal(statusCode, exception.StatusCode);
    }

    [Fact]
    public async Task GetSuggestions_HttpClientTimeout_ThrowsException()
    {
        // Arrange
        HttpClient httpClient = MockHttp.ThrowingClient(new TaskCanceledException("Request timed out"));
        SuggestionHttpClient suggestionHttpClient = new(httpClient);

        // Act & Assert
        await Assert.ThrowsAsync<TaskCanceledException>(
            () => suggestionHttpClient.GetSuggestions("test query"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\n\t")]
    [InlineData("very long query that might cause issues with the API endpoint and should still be handled properly")]
    public async Task GetSuggestions_EdgeCaseSearchQueries_ReturnEmptyResults(string query)
    {
        // Arrange
        HttpClient httpClient = MockHttp.Client(HttpStatusCode.OK, errorResponse1);  // Empty response
        SuggestionHttpClient suggestionHttpClient = new(httpClient);

        // Act
        SuggestionsResponseDataModel? result = await suggestionHttpClient.GetSuggestions(query);

        // Assert
        Assert.NotNull(result);
        Assert.NotNull(result.Suggestions);
        Assert.Empty(result.Suggestions);
    }

    [Theory]
    [InlineData("Schitt's Creek", "Schitt%27s%20Creek")]
    [InlineData("Ocean's 11", "Ocean%27s%2011")]
    [InlineData("Amélie", "Am%C3%A9lie")]
    [InlineData("What/If?", "What%2FIf%3F")]
    [InlineData("50% off & more #1", "50%25%20off%20%26%20more%20%231")]
    [InlineData("\"quoted\" <tag>", "%22quoted%22%20%3Ctag%3E")]
    public async Task GetSuggestions_SpecialCharactersInSearchQuery_PercentEncodesTheUrlPath(string query, string expectedEncodedQuery)
    {
        // Arrange
        Uri? requestUri = null;
        Mock<HttpMessageHandler> httpMessageHandlerMock = new();
        httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .Callback<HttpRequestMessage, CancellationToken>((request, _) => requestUri = request.RequestUri)
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(errorResponse1)
            });

        HttpClient httpClient = new(httpMessageHandlerMock.Object);
        SuggestionHttpClient suggestionHttpClient = new(httpClient);

        // Act
        SuggestionsResponseDataModel? result = await suggestionHttpClient.GetSuggestions(query);

        // Assert
        Assert.NotNull(result);
        Assert.NotNull(requestUri);
        Assert.Equal($"https://v3.sg.media-imdb.com/suggestion/a/{expectedEncodedQuery}.json", requestUri.AbsoluteUri);
    }
}
