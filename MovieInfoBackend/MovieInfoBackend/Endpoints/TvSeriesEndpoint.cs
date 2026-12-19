using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using MovieInfoBackend.DataModels;
using MovieInfoBackend.Helpers;
using static MovieInfoBackend.Helpers.ProgramConstants;  // for ApiRoutePrefix
using MovieInfoBackend.ViewModels;
using static MovieInfoBackend.DataModels.TmdbConfigurationCountriesResponseDataModel;
using static MovieInfoBackend.DataModels.TmdbConfigurationLanguagesResponseDataModel;

namespace MovieInfoBackend.Endpoints;

public class TvSeriesEndpoint
{
    public const string CachePrefix = "tv_series-";

    public static void Map(WebApplication app)
    {
        app.MapGet($"{ApiRoutePrefix}/tvseries", [Authorize]
        async (
                string? imdbId,
                int? tmdbId,
                [FromServices] SuggestionHttpClient suggestionHttpClient,
                [FromServices] OmdbHttpClient omdbHttpClient,
                [FromServices] TmdbHttpClient tmdbHttpClient,
                [FromServices] WikipediaHttpClient wikipediaHttpClient,
                [FromServices] WikidataHttpClient wikidataHttpClient,
                [FromServices] IMemoryCache cache,
                CancellationToken cancellationToken) =>  // cancelled when the caller goes away, which ends the lookups
            {
                if (imdbId == null)
                {
                    imdbId = await EndpointHelper.GetImdbId(tmdbId, CachePrefix, cache, async id => (await tmdbHttpClient.GetTvSeriesExternalIds(id, cancellationToken))?.ImdbId);
                    if (imdbId == null)
                    {
                        return EndpointHelper.NoImdbId("TV series", tmdbId);
                    }
                }
                else if (!ImdbIdHelper.IsTitleId(imdbId))
                {
                    return EndpointHelper.InvalidImdbId("tt");
                }
                else
                {
                    // The IMDB ID says which series it is. A TMDB ID sent along with it is not used (see MovieEndpoint for why).
                    tmdbId = null;
                }

                string tvSeriesCacheKey = CachePrefix + imdbId;
                if (cache.TryGetValue(tvSeriesCacheKey, out IResult? cachedTvSeries) && cachedTvSeries != null)
                {
                    return cachedTvSeries;
                }

                // Everything is asked for at once, as far as that goes: some lookups need the answer to another first
                Task<SuggestionViewModel?> suggestionTask = SuggestionEndpoint.GetSuggestionViewModel(imdbId, suggestionHttpClient, cache, cancellationToken);
                Task<OmdbResponseDataModel?> omdbTask = MovieEndpoint.GetOmdbData(imdbId, omdbHttpClient, cancellationToken);
                Task<ConfigurationCountriesLookup?> countriesTask = tmdbHttpClient.GetCountries(cancellationToken);
                Task<ConfigurationLanguagesLookup?> languagesTask = tmdbHttpClient.GetLanguages(cancellationToken);
                Task<List<AspectRatioViewModel>?> aspectRatiosTask = MovieEndpoint.GetAspectRatios(imdbId, wikidataHttpClient, cancellationToken);
                // Wikidata knows the series' Wikipedia page by its IMDB ID, which is exact (a search by name can land on another series, or on what a series is named after)
                Task<string?> wikidataWikipediaLinkTask = MovieEndpoint.GetWikidataWikipediaLink(imdbId, wikidataHttpClient, cancellationToken);
                if ((tmdbId ?? (await tmdbHttpClient.GetFindByImdbIdResults(imdbId, cancellationToken))?.TvResults?.FirstOrDefault()?.TmdbId) is not int tmdbTvSeriesId)
                {
                    return Results.NotFound($"TV series for search '{imdbId}' was not found in the TMDB.");
                }
                // One call: the credits and the watch providers come with the series (see TmdbHttpClient.GetTvSeries)
                Task<TmdbTvSeriesResponseDataModel?> tmdbTvSeriesTask = tmdbHttpClient.GetTvSeries(tmdbTvSeriesId, cancellationToken);
                // Without a page from Wikidata, Wikipedia is searched by the name from the suggestion, so that lookup can only start once the suggestion is in
                SuggestionViewModel? suggestion = await suggestionTask;
                // The link is "" when Wikipedia has no page for the series, null when the lookup failed (or had no name to search for)
                Task<string?> wikipediaLinkTask = MovieEndpoint.GetWikipediaLink(wikidataWikipediaLinkTask,
                    suggestion == null ? null : () => wikipediaHttpClient.GetTvSeriesLink(suggestion.Name, cancellationToken), cancellationToken);

                await Task.WhenAll(omdbTask, countriesTask, languagesTask, aspectRatiosTask, tmdbTvSeriesTask, wikipediaLinkTask);

                TmdbTvSeriesResponseDataModel? tmdbTvSeries = await tmdbTvSeriesTask;
                TmdbTvSeriesAggregateCreditsResponseDataModel? tmdbCredits = tmdbTvSeries?.AggregateCredits;
                TmdbWatchProvidersResponseDataModel? tmdbWatchProviders = tmdbTvSeries?.WatchProviders;
                ConfigurationCountriesLookup? countries = await countriesTask;
                ConfigurationLanguagesLookup? languages = await languagesTask;
                if (suggestion == null || tmdbTvSeries == null || tmdbCredits == null || tmdbWatchProviders == null || countries == null || languages == null)
                {
                    return EndpointHelper.SourceDataUnavailable("TV series", "IMDB or the TMDB", imdbId,
                        (suggestion, "IMDB suggestion"), (tmdbTvSeries, "TMDB details"), (tmdbCredits, "TMDB aggregate credits"),
                        (tmdbWatchProviders, "TMDB watch providers"), (countries, "TMDB countries"), (languages, "TMDB languages"));
                }

                // The OMDB's data, the link and the aspect ratios are extras, which the page does without when they are null: that is how each of them says that its lookup failed
                OmdbResponseDataModel? omdb = await omdbTask;
                string? wikipediaLink = await wikipediaLinkTask;
                List<AspectRatioViewModel>? aspectRatios = await aspectRatiosTask;

                return cache.CacheJson(tvSeriesCacheKey, new TvSeriesViewModel(suggestion,
                                                                               omdb ?? OmdbResponseDataModel.GetEmptyOmdbResponseDataModel(),
                                                                               tmdbTvSeries,
                                                                               tmdbCredits,
                                                                               tmdbWatchProviders,
                                                                               countries,
                                                                               languages,
                                                                               wikipediaLink,
                                                                               aspectRatios),
                                       isComplete: omdb != null && wikipediaLink != null && aspectRatios != null);
            }
        )
        .WithSummary("TV Series")
        .WithDescription("Searches IMDB, TMDB, OMDB, Wikipedia, and Wikidata for detailed information on TV series, looked up by IMDB ID or by TMDB ID.")
        .RequireAuthorization(ProgramConstants.LoggedInUsersOnlyPolicyName)
        .RequireAuthorization(ProgramConstants.SearchUsersOnlyPolicyName)
        .RequireRateLimiting(ProgramConstants.TokenRateLimiterPolicyName)
        .SourceFailuresAsBadGateway("TV series")
        .CachedByBrowser(ProgramConfig.BrowserCacheTimeForDetails);
    }
}
