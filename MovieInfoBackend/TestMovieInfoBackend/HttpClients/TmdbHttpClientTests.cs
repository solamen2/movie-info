using MovieInfoBackend.DataModels;
using System.Net;
using System.Text.Json.Nodes;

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
        [nameof(TmdbHttpClient.GetMovieExternalIds)] = async client => await client.GetMovieExternalIds(1),
        [nameof(TmdbHttpClient.GetPerson)] = async client => await client.GetPerson(1),
        [nameof(TmdbHttpClient.GetPersonExternalIds)] = async client => await client.GetPersonExternalIds(1),
        [nameof(TmdbHttpClient.GetTvEpisode)] = async client => await client.GetTvEpisode(1, 1, 1),
        [nameof(TmdbHttpClient.GetTvSeason)] = async client => await client.GetTvSeason(1, 1),
        [nameof(TmdbHttpClient.GetTvSeries)] = async client => await client.GetTvSeries(1),
        [nameof(TmdbHttpClient.GetTvSeriesExternalIds)] = async client => await client.GetTvSeriesExternalIds(1),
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

    // A details response as the TMDB sends it when asked to append others to it: each of those under its name, without
    // the "id" it has as a response of its own
    private static string WithAppended(string detailsFile, params (string Name, string File)[] parts)
    {
        JsonObject details = JsonNode.Parse(TestFiles.Read(detailsFile))?.AsObject() ?? throw new ArgumentException($"{detailsFile} is not a JSON object.");
        foreach ((string name, string file) in parts)
        {
            JsonObject part = JsonNode.Parse(TestFiles.Read(file))?.AsObject() ?? throw new ArgumentException($"{file} is not a JSON object.");
            part.Remove("id");
            details[name] = part;
        }

        return details.ToJsonString();
    }

    [Fact]
    public async Task GetMovie_AnswerWithAppendedParts_ReturnsThemWithTheMovie()
    {
        // Arrange
        TmdbHttpClient tmdbHttpClient = new(MockHttp.Client(HttpStatusCode.OK, WithAppended("TmdbHttpClientMovieResponse.json",
            ("credits", "TmdbHttpClientMovieCreditsResponse.json"), ("watch/providers", "TmdbHttpClientMovieWatchProvidersResponse.json"))), MockHttp.Cache());

        // Act
        TmdbMovieResponseDataModel? movie = await tmdbHttpClient.GetMovie(1);

        // Assert
        Assert.NotNull(movie);
        Assert.NotEmpty(movie.Title);
        Assert.NotNull(movie.Credits);
        Assert.NotEmpty(movie.Credits.Cast);
        Assert.NotNull(movie.WatchProviders);
        Assert.NotNull(movie.WatchProviders.Results);
    }

    [Fact]
    public async Task GetPerson_AnswerWithAppendedParts_ReturnsThemWithThePerson()
    {
        // Arrange
        TmdbHttpClient tmdbHttpClient = new(MockHttp.Client(HttpStatusCode.OK, WithAppended("TmdbHttpClientPersonResponse.json",
            ("movie_credits", "TmdbHttpClientPersonMovieCreditsResponse.json"), ("tv_credits", "TmdbHttpClientPersonTvSeriesCreditsResponse.json"),
            ("images", "TmdbHttpClientPersonImagesResponse.json"))), MockHttp.Cache());

        // Act
        TmdbPersonResponseDataModel? person = await tmdbHttpClient.GetPerson(1);

        // Assert
        Assert.NotNull(person);
        Assert.NotEmpty(person.Name);
        Assert.NotNull(person.MovieCredits);
        Assert.NotEmpty(person.MovieCredits.Cast);
        Assert.NotNull(person.TvSeriesCredits);
        Assert.NotEmpty(person.TvSeriesCredits.Cast);
        Assert.NotNull(person.Images);
        Assert.NotEmpty(person.Images.Profiles);
    }

    [Fact]
    public async Task GetTvSeries_AnswerWithAppendedParts_ReturnsThemWithTheSeries()
    {
        // Arrange
        TmdbHttpClient tmdbHttpClient = new(MockHttp.Client(HttpStatusCode.OK, WithAppended("TmdbHttpClientTvSeriesResponse.json",
            ("aggregate_credits", "TmdbHttpClientTvSeriesAggregateCreditsResponse.json"), ("watch/providers", "TmdbHttpClientTvSeriesWatchProvidersResponse.json"))), MockHttp.Cache());

        // Act
        TmdbTvSeriesResponseDataModel? tvSeries = await tmdbHttpClient.GetTvSeries(1);

        // Assert
        Assert.NotNull(tvSeries);
        Assert.NotEmpty(tvSeries.Name);
        Assert.NotNull(tvSeries.AggregateCredits);
        Assert.NotEmpty(tvSeries.AggregateCredits.Cast);
        Assert.NotNull(tvSeries.WatchProviders);
        Assert.NotNull(tvSeries.WatchProviders.Results);
    }

    [Fact]
    public async Task GetTvSeason_AnswerWithAppendedParts_ReturnsThemWithTheSeason()
    {
        // Arrange
        TmdbHttpClient tmdbHttpClient = new(MockHttp.Client(HttpStatusCode.OK, WithAppended("TmdbHttpClientTvSeasonResponse.json",
            ("watch/providers", "TmdbHttpClientTvSeasonWatchProvidersResponse.json"))), MockHttp.Cache());

        // Act
        TmdbTvSeasonResponseDataModel? tvSeason = await tmdbHttpClient.GetTvSeason(1, 1);

        // Assert
        Assert.NotNull(tvSeason);
        Assert.NotEmpty(tvSeason.Episodes);
        Assert.NotNull(tvSeason.WatchProviders);
        Assert.NotNull(tvSeason.WatchProviders.Results);
    }

    [Fact]
    public async Task GetTvEpisode_AnswerWithAppendedParts_ReturnsThemWithTheEpisode()
    {
        // Arrange
        TmdbHttpClient tmdbHttpClient = new(MockHttp.Client(HttpStatusCode.OK, WithAppended("TmdbHttpClientTvEpisodeResponse.json",
            ("credits", "TmdbHttpClientTvEpisodeCreditsResponse.json"), ("external_ids", "TmdbHttpClientTvEpisodeExternalIdsResponse.json"))), MockHttp.Cache());

        // Act
        TmdbTvEpisodeResponseDataModel? tvEpisode = await tmdbHttpClient.GetTvEpisode(1, 1, 1);

        // Assert
        Assert.NotNull(tvEpisode);
        Assert.NotEmpty(tvEpisode.Name);
        Assert.NotNull(tvEpisode.Credits);
        Assert.NotEmpty(tvEpisode.Credits.Cast);
        Assert.NotNull(tvEpisode.ExternalIds);
        Assert.False(string.IsNullOrWhiteSpace(tvEpisode.ExternalIds.ImdbId));
    }

    [Fact]
    public async Task GetMovie_AnswerWithoutAppendedParts_ReturnsTheMovieWithoutThem()
    {
        // Arrange
        TmdbHttpClient tmdbHttpClient = new(MockHttp.Client(HttpStatusCode.OK, TestFiles.Read("TmdbHttpClientMovieResponse.json")), MockHttp.Cache());

        // Act
        TmdbMovieResponseDataModel? movie = await tmdbHttpClient.GetMovie(1);

        // Assert
        Assert.NotNull(movie);
        Assert.Null(movie.Credits);
        Assert.Null(movie.WatchProviders);
    }
}
