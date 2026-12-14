using System.Text.Json.Nodes;
using MovieInfoBackend.DataModels;
using MovieInfoBackend.ViewModels;

namespace TestMovieInfoBackend.DataModels;

// The TMDB sends null for (or leaves out) many fields of its less complete entries: image paths, dates, runtimes, IDs
// on other sites, and so on. These tests take the ordinary test responses, blank those fields the way the TMDB does,
// and check that the responses still deserialize (a null for a non-nullable number, or a missing required field,
// would throw).
public class TmdbNullableFieldsDataModelTests
{
    private static JsonObject ReadTestData(string filename)
    {
        JsonNode? node = JsonNode.Parse(File.ReadAllText($"../../../TestData/{filename}"));
        Assert.NotNull(node);
        return node.AsObject();
    }

    private static JsonObject FirstOf(JsonObject parent, string arrayName)
    {
        JsonNode? first = parent[arrayName]?.AsArray()[0];
        Assert.NotNull(first);
        return first.AsObject();
    }

    private static void SetNull(JsonObject jsonObject, params string[] names)
    {
        foreach (string name in names)
        {
            Assert.True(jsonObject.ContainsKey(name), $"Test data has no \"{name}\"");
            jsonObject[name] = null;
        }
    }

    private static void Remove(JsonObject jsonObject, params string[] names)
    {
        foreach (string name in names)
        {
            Assert.True(jsonObject.Remove(name), $"Test data has no \"{name}\"");
        }
    }

    [Fact]
    public void GetMovieModelFromResponse_NullFields_ReturnsModelWithNulls()
    {
        JsonObject movie = ReadTestData("TmdbHttpClientMovieResponse.json");
        SetNull(movie, "backdrop_path", "imdb_id", "poster_path");

        TmdbMovieResponseDataModel? movieResponse = TmdbHttpClient.GetModelFromResponse<TmdbMovieResponseDataModel>(movie.ToJsonString());

        Assert.NotNull(movieResponse);
        Assert.Null(movieResponse.BackdropPath);
        Assert.Null(movieResponse.ImdbId);
        Assert.Null(movieResponse.PosterPath);
    }

    [Fact]
    public void GetPersonModelFromResponse_NullFields_ReturnsModelWithNulls()
    {
        JsonObject person = ReadTestData("TmdbHttpClientPersonResponse.json");
        SetNull(person, "birthday", "imdb_id", "known_for_department", "place_of_birth");

        TmdbPersonResponseDataModel? personResponse = TmdbHttpClient.GetModelFromResponse<TmdbPersonResponseDataModel>(person.ToJsonString());

        Assert.NotNull(personResponse);
        Assert.Null(personResponse.Birthday);
        Assert.Null(personResponse.ImdbId);
        Assert.Null(personResponse.KnownForDepartment);
        Assert.Null(personResponse.PlaceOfBirth);
    }

    [Fact]
    public void GetPersonMovieCreditsModelFromResponse_NullAndMissingFields_ReturnsModelWithNulls()
    {
        JsonObject credits = ReadTestData("TmdbHttpClientPersonMovieCreditsResponse.json");
        foreach (string arrayName in new[] { "cast", "crew" })
        {
            JsonObject credit = FirstOf(credits, arrayName);
            SetNull(credit, "backdrop_path", "poster_path");
            // The TMDB has been seen to send a credit without any of these
            Remove(credit, "genre_ids", "popularity", "release_date", "softcore", "video", "vote_average", "vote_count");
        }

        TmdbPersonMovieCreditsResponseDataModel? creditsResponse = TmdbHttpClient.GetModelFromResponse<TmdbPersonMovieCreditsResponseDataModel>(credits.ToJsonString());

        Assert.NotNull(creditsResponse);
        Assert.Null(creditsResponse.Cast[0].PosterPath);
        Assert.Null(creditsResponse.Cast[0].ReleaseDate);
        Assert.Null(creditsResponse.Crew[0].PosterPath);
        Assert.Null(creditsResponse.Crew[0].ReleaseDate);
        Assert.Null(new PersonMovieCastViewModel(creditsResponse.Cast[0]).ReleaseDate);
        Assert.Null(new PersonMovieCrewViewModel(creditsResponse.Crew[0]).PosterPath);
    }

    [Fact]
    public void GetPersonTvSeriesCreditsModelFromResponse_NullFields_ReturnsModelWithNulls()
    {
        JsonObject credits = ReadTestData("TmdbHttpClientPersonTvSeriesCreditsResponse.json");
        SetNull(FirstOf(credits, "cast"), "backdrop_path", "poster_path", "first_credit_air_date");
        SetNull(FirstOf(credits, "crew"), "backdrop_path", "poster_path");

        TmdbPersonTvSeriesCreditsResponseDataModel? creditsResponse = TmdbHttpClient.GetModelFromResponse<TmdbPersonTvSeriesCreditsResponseDataModel>(credits.ToJsonString());

        Assert.NotNull(creditsResponse);
        Assert.Null(creditsResponse.Cast[0].PosterPath);
        Assert.Null(creditsResponse.Cast[0].FirstCreditAirDate);
        Assert.Null(creditsResponse.Crew[0].PosterPath);
    }

    [Fact]
    public void GetTvSeriesModelFromResponse_NullAndMissingFields_ReturnsModelWithNulls()
    {
        JsonObject tvSeries = ReadTestData("TmdbHttpClientTvSeriesResponse.json");
        SetNull(tvSeries, "backdrop_path", "poster_path", "number_of_episodes");
        SetNull(FirstOf(tvSeries, "seasons"), "poster_path");
        JsonObject? lastEpisodeToAir = tvSeries["last_episode_to_air"]?.AsObject();
        Assert.NotNull(lastEpisodeToAir);
        SetNull(lastEpisodeToAir, "production_code", "still_path", "runtime");
        Remove(lastEpisodeToAir, "show_id");

        TmdbTvSeriesResponseDataModel? tvSeriesResponse = TmdbHttpClient.GetModelFromResponse<TmdbTvSeriesResponseDataModel>(tvSeries.ToJsonString());

        Assert.NotNull(tvSeriesResponse);
        Assert.Null(tvSeriesResponse.BackdropPath);
        Assert.Null(tvSeriesResponse.PosterPath);
        Assert.Null(tvSeriesResponse.NumberOfEpisodes);
        Assert.Null(tvSeriesResponse.Seasons[0].PosterPath);
        Assert.NotNull(tvSeriesResponse.LastEpisodeToAir);
        Assert.Null(tvSeriesResponse.LastEpisodeToAir.ShowId);
        Assert.Null(tvSeriesResponse.LastEpisodeToAir.StillPath);
    }

    [Fact]
    public void GetTvSeasonModelFromResponse_NullAndMissingFields_ReturnsModelWithNulls()
    {
        JsonObject tvSeason = ReadTestData("TmdbHttpClientTvSeasonResponse.json");
        SetNull(tvSeason, "poster_path");
        JsonObject episode = FirstOf(tvSeason, "episodes");
        SetNull(episode, "production_code", "runtime", "still_path");
        Remove(episode, "show_id");

        TmdbTvSeasonResponseDataModel? tvSeasonResponse = TmdbHttpClient.GetModelFromResponse<TmdbTvSeasonResponseDataModel>(tvSeason.ToJsonString());

        Assert.NotNull(tvSeasonResponse);
        Assert.Null(tvSeasonResponse.PosterPath);
        TmdbTvSeasonEpisodeDataModel firstEpisode = tvSeasonResponse.Episodes[0];
        Assert.Null(firstEpisode.ProductionCode);
        Assert.Null(firstEpisode.Runtime);
        Assert.Null(firstEpisode.ShowId);
        Assert.Null(firstEpisode.StillPath);
        TvSeasonEpisodeViewModel episodeViewModel = new(firstEpisode);
        Assert.Null(episodeViewModel.Runtime);
        Assert.Null(episodeViewModel.StillPath);
    }

    [Fact]
    public void GetTvEpisodeModelFromResponse_NullFields_ReturnsModelWithNulls()
    {
        JsonObject tvEpisode = ReadTestData("TmdbHttpClientTvEpisodeResponse.json");
        SetNull(tvEpisode, "production_code", "runtime", "still_path");

        TmdbTvEpisodeResponseDataModel? tvEpisodeResponse = TmdbHttpClient.GetModelFromResponse<TmdbTvEpisodeResponseDataModel>(tvEpisode.ToJsonString());

        Assert.NotNull(tvEpisodeResponse);
        Assert.Null(tvEpisodeResponse.ProductionCode);
        Assert.Null(tvEpisodeResponse.Runtime);
        Assert.Null(tvEpisodeResponse.StillPath);
    }

    [Fact]
    public void GetExternalIdsModelsFromResponse_NullFields_ReturnsModelsWithNulls()
    {
        JsonObject movieIds = ReadTestData("TmdbHttpClientMovieExternalIdsResponse.json");
        SetNull(movieIds, "imdb_id");
        JsonObject personIds = ReadTestData("TmdbHttpClientPersonExternalIdsResponse.json");
        SetNull(personIds, "freebase_mid", "freebase_id", "imdb_id");
        JsonObject tvSeriesIds = ReadTestData("TmdbHttpClientTvSeriesExternalIdsResponse.json");
        SetNull(tvSeriesIds, "imdb_id", "freebase_mid", "freebase_id", "wikidata_id");
        JsonObject tvEpisodeIds = ReadTestData("TmdbHttpClientTvEpisodeExternalIdsResponse.json");
        SetNull(tvEpisodeIds, "imdb_id", "freebase_mid", "freebase_id", "wikidata_id");

        Assert.Null(TmdbHttpClient.GetModelFromResponse<TmdbMovieExternalIdsResponseDataModel>(movieIds.ToJsonString())?.ImdbId);
        Assert.Null(TmdbHttpClient.GetModelFromResponse<TmdbPersonExternalIdsResponseDataModel>(personIds.ToJsonString())?.ImdbId);
        Assert.Null(TmdbHttpClient.GetModelFromResponse<TmdbTvSeriesExternalIdsResponseDataModel>(tvSeriesIds.ToJsonString())?.WikidataId);
        Assert.Null(TmdbHttpClient.GetModelFromResponse<TmdbTvEpisodeExternalIdsResponseDataModel>(tvEpisodeIds.ToJsonString())?.WikidataId);
    }
}
