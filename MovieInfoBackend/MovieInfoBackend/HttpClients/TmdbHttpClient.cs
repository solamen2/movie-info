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

    public Task<TmdbMovieResponseDataModel?> GetMovie(int movieTmdbId)
    {
        return Get<TmdbMovieResponseDataModel>($"movie/{movieTmdbId}");
    }

    public Task<TmdbMovieCreditsResponseDataModel?> GetMovieCredits(int movieTmdbId)
    {
        return Get<TmdbMovieCreditsResponseDataModel>($"movie/{movieTmdbId}/credits");
    }

    public Task<TmdbMovieExternalIdsResponseDataModel?> GetMovieExternalIds(int movieTmdbId)
    {
        return Get<TmdbMovieExternalIdsResponseDataModel>($"movie/{movieTmdbId}/external_ids");
    }

    public Task<TmdbPersonResponseDataModel?> GetPerson(int personTmdbId)
    {
        return Get<TmdbPersonResponseDataModel>($"person/{personTmdbId}");
    }

    public Task<TmdbPersonExternalIdsResponseDataModel?> GetPersonExternalIds(int personTmdbId)
    {
        return Get<TmdbPersonExternalIdsResponseDataModel>($"person/{personTmdbId}/external_ids");
    }

    public Task<TmdbPersonImagesResponseDataModel?> GetPersonImages(int personTmdbId)
    {
        return Get<TmdbPersonImagesResponseDataModel>($"person/{personTmdbId}/images");
    }

    public Task<TmdbPersonMovieCreditsResponseDataModel?> GetPersonMovieCredits(int personTmdbId)
    {
        return Get<TmdbPersonMovieCreditsResponseDataModel>($"person/{personTmdbId}/movie_credits");
    }

    public Task<TmdbPersonTvSeriesCreditsResponseDataModel?> GetPersonTvSeriesCredits(int personTmdbId)
    {
        return Get<TmdbPersonTvSeriesCreditsResponseDataModel>($"person/{personTmdbId}/tv_credits");
    }

    public Task<TmdbTvEpisodeResponseDataModel?> GetTvEpisode(int tvSeriesTmdbId, int seasonNumber, int episodeNumber)
    {
        return Get<TmdbTvEpisodeResponseDataModel>($"tv/{tvSeriesTmdbId}/season/{seasonNumber}/episode/{episodeNumber}");
    }

    public Task<TmdbTvEpisodeCreditsResponseDataModel?> GetTvEpisodeCredits(int tvSeriesTmdbId, int seasonNumber, int episodeNumber)
    {
        return Get<TmdbTvEpisodeCreditsResponseDataModel>($"tv/{tvSeriesTmdbId}/season/{seasonNumber}/episode/{episodeNumber}/credits");
    }

    public Task<TmdbTvEpisodeExternalIdsResponseDataModel?> GetTvEpisodeExternalIds(int tvSeriesTmdbId, int seasonNumber, int episodeNumber)
    {
        return Get<TmdbTvEpisodeExternalIdsResponseDataModel>($"tv/{tvSeriesTmdbId}/season/{seasonNumber}/episode/{episodeNumber}/external_ids");
    }

    public Task<TmdbTvSeasonResponseDataModel?> GetTvSeason(int tvSeriesTmdbId, int seasonNumber)
    {
        return Get<TmdbTvSeasonResponseDataModel>($"tv/{tvSeriesTmdbId}/season/{seasonNumber}");
    }

    public Task<TmdbTvSeriesResponseDataModel?> GetTvSeries(int tvSeriesTmdbId)
    {
        return Get<TmdbTvSeriesResponseDataModel>($"tv/{tvSeriesTmdbId}");
    }

    public Task<TmdbTvSeriesAggregateCreditsResponseDataModel?> GetTvSeriesAggregateCredits(int tvSeriesTmdbId)
    {
        return Get<TmdbTvSeriesAggregateCreditsResponseDataModel>($"tv/{tvSeriesTmdbId}/aggregate_credits");
    }

    public Task<TmdbTvSeriesExternalIdsResponseDataModel?> GetTvSeriesExternalIds(int tvSeriesTmdbId)
    {
        return Get<TmdbTvSeriesExternalIdsResponseDataModel>($"tv/{tvSeriesTmdbId}/external_ids");
    }

    public Task<TmdbWatchProvidersResponseDataModel?> GetMovieWatchProviders(int movieTmdbId)
    {
        return Get<TmdbWatchProvidersResponseDataModel>($"movie/{movieTmdbId}/watch/providers");
    }

    public Task<TmdbWatchProvidersResponseDataModel?> GetTvSeasonWatchProviders(int tvSeriesTmdbId, int seasonNumber)
    {
        return Get<TmdbWatchProvidersResponseDataModel>($"tv/{tvSeriesTmdbId}/season/{seasonNumber}/watch/providers");
    }

    public Task<TmdbWatchProvidersResponseDataModel?> GetTvSeriesWatchProviders(int tvSeriesTmdbId)
    {
        return Get<TmdbWatchProvidersResponseDataModel>($"tv/{tvSeriesTmdbId}/watch/providers");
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
