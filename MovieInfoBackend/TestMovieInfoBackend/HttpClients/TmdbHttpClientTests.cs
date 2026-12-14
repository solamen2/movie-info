using MovieInfoBackend.DataModels;
using System.Net;

namespace TestMovieInfoBackend.HttpClients;

public class TmdbHttpClientTests
{
    private readonly string findByImdbIdErrorResponse = TestFiles.Read("TmdbHttpClientFindByImdbIdErrorResponse.json");

    // Every call the client can make to the TMDB, by the name of its method. (The IDs don't matter: the TMDB is a mock.)
    private static readonly Dictionary<string, Func<TmdbHttpClient, Task<object?>>> Calls = new()
    {
        [nameof(TmdbHttpClient.GetCountries)] = async client => await client.GetCountries(),
        [nameof(TmdbHttpClient.GetLanguages)] = async client => await client.GetLanguages(),
        [nameof(TmdbHttpClient.GetFindByImdbIdResults)] = async client => await client.GetFindByImdbIdResults("test"),
        [nameof(TmdbHttpClient.GetMovie)] = async client => await client.GetMovie(1),
        [nameof(TmdbHttpClient.GetMovieCredits)] = async client => await client.GetMovieCredits(1),
        [nameof(TmdbHttpClient.GetMovieExternalIds)] = async client => await client.GetMovieExternalIds(1),
        [nameof(TmdbHttpClient.GetMovieWatchProviders)] = async client => await client.GetMovieWatchProviders(1),
        [nameof(TmdbHttpClient.GetPerson)] = async client => await client.GetPerson(1),
        [nameof(TmdbHttpClient.GetPersonExternalIds)] = async client => await client.GetPersonExternalIds(1),
        [nameof(TmdbHttpClient.GetPersonImages)] = async client => await client.GetPersonImages(1),
        [nameof(TmdbHttpClient.GetPersonMovieCredits)] = async client => await client.GetPersonMovieCredits(1),
        [nameof(TmdbHttpClient.GetPersonTvSeriesCredits)] = async client => await client.GetPersonTvSeriesCredits(1),
        [nameof(TmdbHttpClient.GetTvEpisode)] = async client => await client.GetTvEpisode(1, 1, 1),
        [nameof(TmdbHttpClient.GetTvEpisodeCredits)] = async client => await client.GetTvEpisodeCredits(1, 1, 1),
        [nameof(TmdbHttpClient.GetTvEpisodeExternalIds)] = async client => await client.GetTvEpisodeExternalIds(1, 1, 1),
        [nameof(TmdbHttpClient.GetTvSeason)] = async client => await client.GetTvSeason(1, 1),
        [nameof(TmdbHttpClient.GetTvSeasonWatchProviders)] = async client => await client.GetTvSeasonWatchProviders(1, 1),
        [nameof(TmdbHttpClient.GetTvSeries)] = async client => await client.GetTvSeries(1),
        [nameof(TmdbHttpClient.GetTvSeriesAggregateCredits)] = async client => await client.GetTvSeriesAggregateCredits(1),
        [nameof(TmdbHttpClient.GetTvSeriesExternalIds)] = async client => await client.GetTvSeriesExternalIds(1),
        [nameof(TmdbHttpClient.GetTvSeriesWatchProviders)] = async client => await client.GetTvSeriesWatchProviders(1),
    };

    public static TheoryData<string> CallNames => [.. Calls.Keys];

    [Fact]
    public void Calls_CoverEveryCallOfTheClient()
    {
        // So that a call added to the client is added to the tests here too
        IEnumerable<string> clientCalls = typeof(TmdbHttpClient).GetMethods()
            .Where(method => method.DeclaringType == typeof(TmdbHttpClient) && !method.IsStatic)
            .Select(method => method.Name);

        Assert.Equal(clientCalls.Order(), Calls.Keys.Order());
    }

    [Theory]
    [InlineData("invalid json")]
    [InlineData("{")]
    [InlineData("}")]
    [InlineData("")]
    [InlineData("   ")]
    public void GetModelFromResponse_InvalidJsonStrings_ThrowsJsonException(string invalidJson)
    {
        // Act & Assert
        Assert.Throws<System.Text.Json.JsonException>(() => TmdbHttpClient.GetConfigurationCountriesModelFromResponse(invalidJson));
        Assert.Throws<System.Text.Json.JsonException>(() => TmdbHttpClient.GetConfigurationLanguagesModelFromResponse(invalidJson));
        Assert.Throws<System.Text.Json.JsonException>(() => TmdbHttpClient.GetModelFromResponse<TmdbIdResponseDataModel>(invalidJson));
        Assert.Throws<System.Text.Json.JsonException>(() => TmdbHttpClient.GetModelFromResponse<TmdbMovieResponseDataModel>(invalidJson));
    }

    [Theory]
    [MemberData(nameof(CallNames))]
    public async Task Call_AnswerIsNotOk_ReturnsNull(string call)
    {
        foreach (HttpStatusCode statusCode in new[] { HttpStatusCode.BadRequest, HttpStatusCode.NotFound, HttpStatusCode.InternalServerError })
        {
            // Arrange
            TmdbHttpClient tmdbHttpClient = new(MockHttp.Client(statusCode, "Not a usable response"), MockHttp.Cache());

            // Act & Assert
            Assert.Null(await Calls[call](tmdbHttpClient));
        }
    }

    [Theory]
    [MemberData(nameof(CallNames))]
    public async Task Call_HttpClientTimeout_ThrowsException(string call)
    {
        // Arrange
        TmdbHttpClient tmdbHttpClient = new(MockHttp.ThrowingClient(new TaskCanceledException("Request timed out")), MockHttp.Cache());

        // Act & Assert
        await Assert.ThrowsAsync<TaskCanceledException>(() => Calls[call](tmdbHttpClient));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\n\t")]
    [InlineData("very long query that might cause issues with the API endpoint and should still be handled properly")]
    public async Task GetFindByImdbIdResults_EdgeCaseImdbIds_ReturnEmptyResults(string query)
    {
        // Arrange
        TmdbHttpClient tmdbHttpClient = new(MockHttp.Client(HttpStatusCode.OK, findByImdbIdErrorResponse), MockHttp.Cache());  // Empty response

        // Act
        TmdbIdResponseDataModel? result = await tmdbHttpClient.GetFindByImdbIdResults(query);

        // Assert
        Assert.NotNull(result);
        Assert.Empty(result.MovieResults);
        Assert.Empty(result.PersonResults);
        Assert.Empty(result.TvResults);
        Assert.Empty(result.TvEpisodeResults);
        Assert.Empty(result.TvSeasonResults);
    }
}
