using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using MovieInfoBackend.DataModels;
using MovieInfoBackend.Helpers;
using static MovieInfoBackend.Helpers.ProgramConstants;  // for ApiRoutePrefix
using MovieInfoBackend.ViewModels;
using System.Diagnostics.CodeAnalysis;
using static MovieInfoBackend.DataModels.TmdbConfigurationCountriesResponseDataModel;
using static MovieInfoBackend.DataModels.TmdbConfigurationLanguagesResponseDataModel;

namespace MovieInfoBackend.Endpoints;

[ExcludeFromCodeCoverage]
public class TvSeriesEndpoint
{
    public const string CachePrefix = "tv_series-";

    public static void Map(WebApplication app)
    {
        app.MapGet($"{ApiRoutePrefix}/tvseries", [Authorize]
        async (
                string? imdbId,
                int? tmdbId,
                ClaimsPrincipal user,
                [FromServices] SuggestionHttpClient suggestionHttpClient,
                [FromServices] OmdbHttpClient omdbHttpClient,
                [FromServices] TmdbHttpClient tmdbHttpClient,
                [FromServices] WikipediaHttpClient wikipediaHttpClient,
                [FromServices] WikidataHttpClient wikidataHttpClient,
                [FromServices] IMemoryCache cache) =>
            {
                imdbId = RequestTextHelper.WithoutLineBreaks(imdbId);
                IResult? tvSeriesViewModelJson;

                try
                {
                    if (imdbId == null)
                    {
                        if (tmdbId == null)
                        {
                            return Results.BadRequest("Either imdbId or tmdbId must be provided.");
                        }
                        imdbId = await GetImdbId(tmdbId.Value, tmdbHttpClient, cache);
                        if (imdbId == null)
                        {
                            AppLog.Here().Debug($"TV series IMDB ID for TMDB ID '{tmdbId}' was null!");
                            return Results.NotFound($"TV series with TMDB ID '{tmdbId}' was not found in the TMDB, or has no IMDB ID.");
                        }
                    }

                    string tvSeriesCacheKey = CachePrefix + imdbId;  // NOTE: We may not hit the cache that often for suggestions, but being a bit paranoid here to minimize impact

                    if (!cache.TryGetValue(tvSeriesCacheKey, out tvSeriesViewModelJson))
                    {
                        string username = user?.Identity?.Name ?? "<no username found>";
                        AppLog.Here().Debug($"Username: {username}");

                        Task<SuggestionViewModel?> suggestionTask = GetSuggestionViewModel(imdbId, suggestionHttpClient, cache);
                        Task<OmdbResponseDataModel?> omdbTvSeriesTask = GetOmdbResponseDataModel(imdbId, omdbHttpClient);
                        Task<ConfigurationCountriesLookup?> tmdbCountriesTask = GetConfigurationCountriesLookup(tmdbHttpClient);
                        Task<ConfigurationLanguagesLookup?> tmdbLanguagesTask = GetConfigurationLanguagesLookup(tmdbHttpClient);
                        Task<List<AspectRatioViewModel>?> aspectRatiosTask = MovieEndpoint.GetAspectRatios(imdbId, wikidataHttpClient);
                        int? tmdbTvSeriesIdNullable = tmdbId ?? await GetTmdbId(imdbId, tmdbHttpClient);
                        if (tmdbTvSeriesIdNullable == null)
                        {
                            AppLog.Here().Debug($"TV series TMDB ID for search '{imdbId}' was null!");
                            return Results.NotFound($"TV series for search '{imdbId}' was not found in the TMDB.");
                        }
                        int tmdbTvSeriesId = tmdbTvSeriesIdNullable.GetValueOrDefault();
                        Task<TmdbTvSeriesResponseDataModel?> tmdbTvSeriesTask = GetTmdbTvSeriesResponseDataModel(tmdbTvSeriesId, tmdbHttpClient);
                        Task<TmdbTvSeriesAggregateCreditsResponseDataModel?> tmdbTvSeriesAggregateCreditsTask = GetTmdbTvSeriesAggregateCreditsResponseDataModel(tmdbTvSeriesId, tmdbHttpClient);
                        Task<TmdbWatchProvidersResponseDataModel?> tmdbTvSeriesWatchProvidersTask = GetWatchProvidersResponseDataModel(tmdbTvSeriesId, tmdbHttpClient);
                        // Wikipedia is searched by the name from the suggestion, so that lookup can only start once the suggestion is in
                        SuggestionViewModel? tvSeriesSuggestionViewModel = await suggestionTask;
                        Task<string?> wikipediaLinkTask = GetWikipediaLink(tvSeriesSuggestionViewModel?.Name, wikipediaHttpClient);

                        // NOTE: Strictly speaking, this is not needed, but it's a good marker for when all tasks have been started
                        await Task.WhenAll(omdbTvSeriesTask, tmdbCountriesTask, tmdbLanguagesTask, aspectRatiosTask, tmdbTvSeriesTask, tmdbTvSeriesAggregateCreditsTask, tmdbTvSeriesWatchProvidersTask, wikipediaLinkTask);

                        OmdbResponseDataModel? omdbTvSeriesResponseDataModel = await omdbTvSeriesTask;
                        ConfigurationCountriesLookup? tmdbConfigurationCountriesLookup = await tmdbCountriesTask;
                        ConfigurationLanguagesLookup? tmdbConfigurationLanguagesLookup = await tmdbLanguagesTask;
                        TmdbTvSeriesResponseDataModel? tmdbTvSeriesResponseDataModel = await tmdbTvSeriesTask;
                        TmdbTvSeriesAggregateCreditsResponseDataModel? tmdbTvSeriesAggregateCreditsResponseDataModel = await tmdbTvSeriesAggregateCreditsTask;
                        TmdbWatchProvidersResponseDataModel? tmdbTvSeriesWatchProvidersResponseDataModel = await tmdbTvSeriesWatchProvidersTask;
                        string? wikipediaLink = await wikipediaLinkTask;
                        List<AspectRatioViewModel>? aspectRatios = await aspectRatiosTask;

                        if (tvSeriesSuggestionViewModel == null)
                        {
                            AppLog.Here().Debug($"TV series SuggestionViewModel for search '{imdbId}' was null!");
                        }
                        if (omdbTvSeriesResponseDataModel == null)
                        {
                            AppLog.Here().Debug($"TV series OmdbResponseDataModel for search '{imdbId}' was null!");
                        }
                        if (tmdbConfigurationCountriesLookup == null)
                        {
                            AppLog.Here().Debug($"Configuration countries dictionary while searching for '{imdbId}' was null!");
                        }
                        if (tmdbConfigurationLanguagesLookup == null)
                        {
                            AppLog.Here().Debug($"Configuration languages dictionary while searching for '{imdbId}' was null!");
                        }
                        if (tmdbTvSeriesResponseDataModel == null)
                        {
                            AppLog.Here().Debug($"TV series TmdbTvSeriesResponseDataModel for search '{imdbId}' and TMDB ID '{tmdbTvSeriesId}' was null!");
                        }
                        if (tmdbTvSeriesAggregateCreditsResponseDataModel == null)
                        {
                            AppLog.Here().Debug($"TV series TmdbTvSeriesAggregateCreditsResponseDataModel for search '{imdbId}' and TMDB ID '{tmdbTvSeriesId}' was null!");
                        }
                        if (tmdbTvSeriesWatchProvidersResponseDataModel == null)
                        {
                            AppLog.Here().Debug($"TV series TmdbWatchProvidersResponseDataModel for search '{imdbId}' and TMDB ID '{tmdbTvSeriesId}' was null!");
                        }
                        if (wikipediaLink == null)
                        {
                            AppLog.Here().Debug($"TV series Wikipedia link for search '{imdbId}' was null!");
                        }
                        if (aspectRatios == null)
                        {
                            AppLog.Here().Debug($"TV series aspect ratios for search '{imdbId}' were null!");
                        }

                        TvSeriesViewModel tvSeriesViewModel;
                        // Null checks all happened above, but there's no good way to let the compiler know about that, so recheck here
                        if (tvSeriesSuggestionViewModel != null
                            && tmdbTvSeriesResponseDataModel != null
                            && tmdbTvSeriesAggregateCreditsResponseDataModel != null
                            && tmdbTvSeriesWatchProvidersResponseDataModel != null
                            && tmdbConfigurationCountriesLookup != null
                            && tmdbConfigurationLanguagesLookup != null)
                        {
                            if (omdbTvSeriesResponseDataModel == null)  // Still lots of good info if this is null, so use an empty object
                            {
                                omdbTvSeriesResponseDataModel = OmdbResponseDataModel.GetEmptyOmdbResponseDataModel();
                            }

                            tvSeriesViewModel = new TvSeriesViewModel(tvSeriesSuggestionViewModel,
                                                                      omdbTvSeriesResponseDataModel,
                                                                      tmdbTvSeriesResponseDataModel,
                                                                      tmdbTvSeriesAggregateCreditsResponseDataModel,
                                                                      tmdbTvSeriesWatchProvidersResponseDataModel,
                                                                      tmdbConfigurationCountriesLookup,
                                                                      tmdbConfigurationLanguagesLookup,
                                                                      wikipediaLink,
                                                                      aspectRatios);
                        }
                        else
                        {
                            return EndpointResultsHelper.SourceDataUnavailable("TV series", "IMDB or the TMDB", imdbId);
                        }

                        tvSeriesViewModelJson = Results.Json(tvSeriesViewModel);

                        MemoryCacheEntryOptions cacheEntryOptions = new MemoryCacheEntryOptions()
                            .SetSize(1)
                            .SetAbsoluteExpiration(TimeSpan.FromDays(1))
                            .SetSlidingExpiration(TimeSpan.FromHours(1));
                        cache.Set(tvSeriesCacheKey, tvSeriesViewModelJson, cacheEntryOptions);
                    }  // end cache block
                }
                catch (Exception e)
                {
                    string username = user.Identity?.Name ?? "<no username found>";

                    AppLog.Here().ForContext("Username", username)
                        .Error(e, $"An error occurred while processing the /tvseries request '{imdbId}'.");

                    throw;
                }

                return tvSeriesViewModelJson;
            }
        )
        .WithSummary("TV Series")
        .WithDescription("Searches IMDB, TMDB, OMDB, Wikipedia, and Wikidata for detailed information on TV series, looked up by IMDB ID or by TMDB ID.")
        .RequireAuthorization(ProgramConstants.LoggedInUsersOnlyPolicyName)
        .RequireAuthorization(ProgramConstants.SearchUsersOnlyPolicyName)
        .RequireRateLimiting(ProgramConstants.TokenRateLimiterPolicyName);
    }

    public static async Task<SuggestionViewModel?> GetSuggestionViewModel(string imdbId, SuggestionHttpClient suggestionHttpClient, IMemoryCache cache)
    {
        string tvSeriesSuggestionCacheKey = CachePrefix + imdbId;  // NOTE: We may not hit the cache that often for suggestions, but being a bit paranoid here to minimize impact

        if (!cache.TryGetValue(tvSeriesSuggestionCacheKey, out SuggestionViewModel? tvSeriesSuggestionViewModel))
        {
            SuggestionsResponseDataModel? suggestionsResponse = await suggestionHttpClient.GetSuggestions(imdbId);

            if (suggestionsResponse == null || suggestionsResponse.Suggestions == null || suggestionsResponse.Suggestions.Length <= 0)
            {
                return null;
            }

            AppLog.Here().Debug($"Suggestions:\n\n{suggestionsResponse}\n\n");   // NOTE: Not destructuring using @ operator because Serilog doesn't let you configure output easily
                                                                                 // (and Seq doesn't support Azure Container Apps, so it's not used in this app)

            SuggestionDataModel? suggestionDataModel = suggestionsResponse.FindByItemId(imdbId);
            if (suggestionDataModel == null)
            {
                AppLog.Here().Warning($"TV series suggestions for '{imdbId}' did not contain that IMDB ID.");
                return null;
            }
            tvSeriesSuggestionViewModel = new SuggestionViewModel(suggestionDataModel);

            MemoryCacheEntryOptions cacheEntryOptions = new MemoryCacheEntryOptions()
                .SetSize(1)
                .SetAbsoluteExpiration(TimeSpan.FromDays(1))
                .SetSlidingExpiration(TimeSpan.FromHours(1));
            cache.Set(tvSeriesSuggestionCacheKey, tvSeriesSuggestionViewModel, cacheEntryOptions);
        }
        return tvSeriesSuggestionViewModel;
    }

    public static async Task<OmdbResponseDataModel?> GetOmdbResponseDataModel(string imdbId, OmdbHttpClient omdbHttpClient)
    {
        OmdbResponseDataModel? omdbTvSeriesDataModelResponse = await omdbHttpClient.GetMedia(imdbId);
        if (omdbTvSeriesDataModelResponse == null)
        {
            return null;
        }

        AppLog.Here().Debug($"OMDB TV series data response:\n\n{omdbTvSeriesDataModelResponse}\n\n");

        return omdbTvSeriesDataModelResponse;
    }

    public static async Task<ConfigurationCountriesLookup?> GetConfigurationCountriesLookup(TmdbHttpClient tmdbHttpClient)
    {
        ConfigurationCountriesLookup? tmdbConfigurationCountriesLookup = await tmdbHttpClient.GetCountries();

        AppLog.Here().Debug($"TMDB configuration countries dictionary:\n\n{tmdbConfigurationCountriesLookup}\n\n");

        return tmdbConfigurationCountriesLookup;
    }

    public static async Task<ConfigurationLanguagesLookup?> GetConfigurationLanguagesLookup(TmdbHttpClient tmdbHttpClient)
    {
        ConfigurationLanguagesLookup? tmdbConfigurationLanguagesLookup = await tmdbHttpClient.GetLanguages();

        AppLog.Here().Debug($"TMDB configuration languages dictionary:\n\n{tmdbConfigurationLanguagesLookup}\n\n");

        return tmdbConfigurationLanguagesLookup;
    }

    public static async Task<string?> GetImdbId(int tmdbId, TmdbHttpClient tmdbHttpClient, IMemoryCache cache)
    {
        string imdbIdCacheKey = $"{CachePrefix}imdb-{tmdbId}";

        if (!cache.TryGetValue(imdbIdCacheKey, out string? imdbId) || imdbId == null)
        {
            TmdbTvSeriesExternalIdsResponseDataModel? externalIdsResponseDataModel = await tmdbHttpClient.GetTvSeriesExternalIds(tmdbId);
            if (externalIdsResponseDataModel == null || string.IsNullOrEmpty(externalIdsResponseDataModel.ImdbId))
            {
                return null;
            }

            AppLog.Here().Debug($"TMDB TV series external IDs response:\n\n{externalIdsResponseDataModel}\n\n");

            imdbId = externalIdsResponseDataModel.ImdbId;

            MemoryCacheEntryOptions cacheEntryOptions = new MemoryCacheEntryOptions()
                .SetSize(1)
                .SetAbsoluteExpiration(TimeSpan.FromDays(1))
                .SetSlidingExpiration(TimeSpan.FromHours(1));
            cache.Set(imdbIdCacheKey, imdbId, cacheEntryOptions);
        }
        return imdbId;
    }

    public static async Task<int?> GetTmdbId(string imdbId, TmdbHttpClient tmdbHttpClient)
    {
        TmdbIdResponseDataModel? tmdbIdResponseDataModel = await tmdbHttpClient.GetFindByImdbIdResults(imdbId);
        if (tmdbIdResponseDataModel == null || tmdbIdResponseDataModel.TvResults == null || tmdbIdResponseDataModel.TvResults.Length <= 0)
        {
            return null;
        }

        AppLog.Here().Debug($"TMDB TV series find by IMDB Id response:\n\n{tmdbIdResponseDataModel}\n\n");

        return tmdbIdResponseDataModel.TvResults[0].TmdbId;
    }

    public static async Task<TmdbTvSeriesResponseDataModel?> GetTmdbTvSeriesResponseDataModel(int tmdbId, TmdbHttpClient tmdbHttpClient)
    {
        TmdbTvSeriesResponseDataModel? tmdbTvSeriesResponseDataModel = await tmdbHttpClient.GetTvSeries(tmdbId);
        if (tmdbTvSeriesResponseDataModel == null)
        {
            return null;
        }

        AppLog.Here().Debug($"TMDB TV series details response:\n\n{tmdbTvSeriesResponseDataModel}\n\n");

        return tmdbTvSeriesResponseDataModel;
    }

    public static async Task<TmdbTvSeriesAggregateCreditsResponseDataModel?> GetTmdbTvSeriesAggregateCreditsResponseDataModel(int tmdbId, TmdbHttpClient tmdbHttpClient)
    {
        TmdbTvSeriesAggregateCreditsResponseDataModel? tmdbTvSeriesAggregateCreditsResponseDataModel = await tmdbHttpClient.GetTvSeriesAggregateCredits(tmdbId);
        if (tmdbTvSeriesAggregateCreditsResponseDataModel == null)
        {
            return null;
        }

        AppLog.Here().Debug($"TMDB TV series aggregate credits response:\n\n{tmdbTvSeriesAggregateCreditsResponseDataModel}\n\n");

        return tmdbTvSeriesAggregateCreditsResponseDataModel;
    }

    public static async Task<TmdbWatchProvidersResponseDataModel?> GetWatchProvidersResponseDataModel(int tmdbId, TmdbHttpClient tmdbHttpClient)
    {
        TmdbWatchProvidersResponseDataModel? tmdbTvSeriesWatchProvidersResponseDataModel = await tmdbHttpClient.GetTvSeriesWatchProviders(tmdbId);
        if (tmdbTvSeriesWatchProvidersResponseDataModel == null)
        {
            return null;
        }

        AppLog.Here().Debug($"TMDB TV series watch providers response:\n\n{tmdbTvSeriesWatchProvidersResponseDataModel}\n\n");

        return tmdbTvSeriesWatchProvidersResponseDataModel;
    }

    // Returns the TV series' Wikipedia page link, "" when Wikipedia has no page for it, or null when the lookup failed (or had no name to search for)
    public static async Task<string?> GetWikipediaLink(string? name, WikipediaHttpClient wikipediaHttpClient)
    {
        if (name == null)
        {
            return null;
        }

        string? wikipediaLink = await wikipediaHttpClient.GetTvSeriesLink(name);
        if (wikipediaLink == null)
        {
            return null;
        }

        AppLog.Here().Debug($"Wikipedia TV series link response:\n\n{wikipediaLink}\n\n");

        return wikipediaLink;
    }
}