using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Net.Http.Headers;
using MovieInfoBackend.DataModels;
using MovieInfoBackend.Helpers;
using static MovieInfoBackend.DataModels.TmdbConfigurationCountriesResponseDataModel;
using static MovieInfoBackend.DataModels.TmdbConfigurationLanguagesResponseDataModel;

namespace MovieInfoBackend.HttpClients;

public class TmdbHttpClient
{
    private readonly HttpClient _httpClient;
    private readonly IMemoryCache _cache;
    private readonly string _readAccessToken;
    public const string CachePrefix = "tmdb-";

    public TmdbHttpClient(HttpClient httpClient, IMemoryCache cache)
    {
        _httpClient = httpClient;
        _cache = cache;

        _readAccessToken = Environment.GetEnvironmentVariable("TMDB_API_READ_ACCESS_TOKEN") ?? "No TMDB Read Access Token Found";

        _httpClient.BaseAddress = new Uri("https://api.themoviedb.org/3/");
        _httpClient.DefaultRequestHeaders.Add(HeaderNames.Accept, "application/json");
        _httpClient.DefaultRequestHeaders.Add(HeaderNames.Referer, "https://movieinfo.dev/");
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _readAccessToken);
    }

    // The countries and languages change about never and are needed for every movie and TV series, so they are cached
    public async Task<ConfigurationCountriesLookup?> GetCountries()
    {
        string countriesCacheKey = CachePrefix + "countries";

        if (!_cache.TryGetValue(countriesCacheKey, out ConfigurationCountriesLookup? countriesLookup))
        {
            string? responseJsonString = await _httpClient.GetStringOrNull("configuration/countries");
            countriesLookup = responseJsonString == null ? null : GetConfigurationCountriesModelFromResponse(responseJsonString)?.GetConfigurationCountriesLookup();
            if (countriesLookup != null)
            {
                _cache.SetForADay(countriesCacheKey, countriesLookup);
            }
        }

        return countriesLookup;
    }

    public async Task<ConfigurationLanguagesLookup?> GetLanguages()
    {
        string languagesCacheKey = CachePrefix + "languages";

        if (!_cache.TryGetValue(languagesCacheKey, out ConfigurationLanguagesLookup? languagesLookup))
        {
            string? responseJsonString = await _httpClient.GetStringOrNull("configuration/languages");
            languagesLookup = responseJsonString == null ? null : GetConfigurationLanguagesModelFromResponse(responseJsonString)?.GetConfigurationLanguagesLookup();
            if (languagesLookup != null)
            {
                _cache.SetForADay(languagesCacheKey, languagesLookup);
            }
        }

        return languagesLookup;
    }

    public Task<TmdbIdResponseDataModel?> GetFindByImdbIdResults(string imdbId)
    {
        return Get<TmdbIdResponseDataModel>($"find/{Uri.EscapeDataString(imdbId)}?external_source=imdb_id");
    }

    // The calls for an item's details below ask for everything else the app shows of that item in the same call
    // ("append_to_response", see https://developer.themoviedb.org/docs/append-to-response), which the TMDB then adds
    // to its answer under the names listed: one call per page instead of one for each part.

    // With the movie's credits and watch providers (Credits and WatchProviders in the model)
    public Task<TmdbMovieResponseDataModel?> GetMovie(int movieTmdbId)
    {
        return Get<TmdbMovieResponseDataModel>($"movie/{movieTmdbId}?append_to_response=credits,watch/providers");
    }

    public Task<TmdbMovieExternalIdsResponseDataModel?> GetMovieExternalIds(int movieTmdbId)
    {
        return Get<TmdbMovieExternalIdsResponseDataModel>($"movie/{movieTmdbId}/external_ids");
    }

    // With the person's movie credits, TV series credits and images (MovieCredits, TvSeriesCredits and Images in the model)
    public Task<TmdbPersonResponseDataModel?> GetPerson(int personTmdbId)
    {
        return Get<TmdbPersonResponseDataModel>($"person/{personTmdbId}?append_to_response=movie_credits,tv_credits,images");
    }

    public Task<TmdbPersonExternalIdsResponseDataModel?> GetPersonExternalIds(int personTmdbId)
    {
        return Get<TmdbPersonExternalIdsResponseDataModel>($"person/{personTmdbId}/external_ids");
    }

    // With the episode's credits and external IDs (Credits and ExternalIds in the model)
    public Task<TmdbTvEpisodeResponseDataModel?> GetTvEpisode(int tvSeriesTmdbId, int seasonNumber, int episodeNumber)
    {
        return Get<TmdbTvEpisodeResponseDataModel>($"tv/{tvSeriesTmdbId}/season/{seasonNumber}/episode/{episodeNumber}?append_to_response=credits,external_ids");
    }

    // With the season's watch providers (WatchProviders in the model)
    public Task<TmdbTvSeasonResponseDataModel?> GetTvSeason(int tvSeriesTmdbId, int seasonNumber)
    {
        return Get<TmdbTvSeasonResponseDataModel>($"tv/{tvSeriesTmdbId}/season/{seasonNumber}?append_to_response=watch/providers");
    }

    // With the series' aggregate credits and watch providers (AggregateCredits and WatchProviders in the model)
    public Task<TmdbTvSeriesResponseDataModel?> GetTvSeries(int tvSeriesTmdbId)
    {
        return Get<TmdbTvSeriesResponseDataModel>($"tv/{tvSeriesTmdbId}?append_to_response=aggregate_credits,watch/providers");
    }

    public Task<TmdbTvSeriesExternalIdsResponseDataModel?> GetTvSeriesExternalIds(int tvSeriesTmdbId)
    {
        return Get<TmdbTvSeriesExternalIdsResponseDataModel>($"tv/{tvSeriesTmdbId}/external_ids");
    }

    // Null when the TMDB's answer is anything but a 200 (an unknown ID, say)
    private async Task<T?> Get<T>(string path) where T : class
    {
        string? responseJsonString = await _httpClient.GetStringOrNull(path);

        return responseJsonString == null ? null : GetModelFromResponse<T>(responseJsonString);
    }

    public static T? GetModelFromResponse<T>(string responseJsonString) where T : class
    {
        return JsonSerializer.Deserialize<T>(responseJsonString);
    }

    public static TmdbConfigurationCountriesResponseDataModel? GetConfigurationCountriesModelFromResponse(string responseJsonString)
    {
        TmdbConfigurationCountryDataModel[]? configurationCountries = JsonSerializer.Deserialize<TmdbConfigurationCountryDataModel[]>(responseJsonString);

        return configurationCountries == null ? null : new() { Countries = configurationCountries };
    }

    public static TmdbConfigurationLanguagesResponseDataModel? GetConfigurationLanguagesModelFromResponse(string responseJsonString)
    {
        TmdbConfigurationLanguageDataModel[]? configurationLanguages = JsonSerializer.Deserialize<TmdbConfigurationLanguageDataModel[]>(responseJsonString);

        return configurationLanguages == null ? null : new() { Languages = configurationLanguages };
    }
}
