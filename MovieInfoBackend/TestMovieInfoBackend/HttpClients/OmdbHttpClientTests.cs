using MovieInfoBackend.DataModels;
using System.Net;

namespace TestMovieInfoBackend.HttpClients;

public class OmdbHttpClientTests
{
    private readonly string errorResponse = TestFiles.Read("OmdbHttpClientErrorResponse.json");

    [Theory]
    [InlineData("invalid json")]
    [InlineData("{")]
    [InlineData("}")]
    [InlineData("")]
    [InlineData("   ")]
    public void GetModelFromResponse_InvalidJsonStrings_ThrowsJsonException(string invalidJson)
    {
        // Act & Assert
        Assert.Throws<System.Text.Json.JsonException>(() => OmdbHttpClient.GetModelFromResponse(invalidJson));
    }

    [Fact]
    public async Task GetMedia_InvalidImdbId_ReturnsNullMediaResponse()
    {
        // Arrange
        HttpClient httpClient = MockHttp.Client(HttpStatusCode.BadRequest, "Invalid response");
        OmdbHttpClient omdbHttpClient = new(httpClient);

        // Act
        OmdbResponseDataModel? mediaResponse = await omdbHttpClient.GetMedia("");

        // Assert
        Assert.Null(mediaResponse);
    }

    [Fact]
    public async Task GetMedia_HttpClientInternalServerError_ReturnsNull()
    {
        // Arrange
        HttpClient httpClient = MockHttp.Client(HttpStatusCode.InternalServerError, "Internal Server Error");
        OmdbHttpClient omdbHttpClient = new(httpClient);

        // Act
        OmdbResponseDataModel? result = await omdbHttpClient.GetMedia("test query");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetMedia_HttpClientTimeout_ThrowsException()
    {
        // Arrange
        HttpClient httpClient = MockHttp.ThrowingClient(new TaskCanceledException("Request timed out"));
        OmdbHttpClient omdbHttpClient = new(httpClient);

        // Act & Assert
        await Assert.ThrowsAsync<TaskCanceledException>(
            () => omdbHttpClient.GetMedia("test query"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\n\t")]
    [InlineData("very long query that might cause issues with the API endpoint and should still be handled properly")]
    public async Task GetMedia_EdgeCaseImdbIds_ReturnEmptyResults(string query)
    {
        // Arrange
        HttpClient httpClient = MockHttp.Client(HttpStatusCode.OK, errorResponse);  // Error response (no usable fields)
        OmdbHttpClient omdbHttpClient = new(httpClient);

        // Act
        OmdbResponseDataModel? result = await omdbHttpClient.GetMedia(query);

        // Assert
        Assert.Null(result);
    }
}
