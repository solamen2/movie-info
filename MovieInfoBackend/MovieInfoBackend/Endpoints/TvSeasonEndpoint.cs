using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using MovieInfoBackend.DataModels;
using MovieInfoBackend.Helpers;
using static MovieInfoBackend.Helpers.ProgramConstants;  // for ApiRoutePrefix
using MovieInfoBackend.ViewModels;

namespace MovieInfoBackend.Endpoints;

public class TvSeasonEndpoint
{
    public const string CachePrefix = "tv_season-";

    public static void Map(WebApplication app)
    {
        app.MapGet($"{ApiRoutePrefix}/tvseason", [Authorize]
        async (
                int tmdbTvSeriesId,
                int seasonNumber,
                [FromServices] TmdbHttpClient tmdbHttpClient,
                [FromServices] IMemoryCache cache,
                CancellationToken cancellationToken) =>  // cancelled when the caller goes away, which ends the lookup
            {
                string tvSeasonCacheKey = $"{CachePrefix}-{tmdbTvSeriesId}-{seasonNumber}";
                if (cache.TryGetValue(tvSeasonCacheKey, out IResult? cachedTvSeason) && cachedTvSeason != null)
                {
                    return cachedTvSeason;
                }

                // One call: the watch providers come with the season (see TmdbHttpClient.GetTvSeason)
                TmdbTvSeasonResponseDataModel? tmdbTvSeason = await tmdbHttpClient.GetTvSeason(tmdbTvSeriesId, seasonNumber, cancellationToken);
                TmdbWatchProvidersResponseDataModel? tmdbWatchProviders = tmdbTvSeason?.WatchProviders;

                return tmdbTvSeason == null
                    ? Results.NotFound($"TV season for search with TV series ID '{tmdbTvSeriesId}' and seasonNumber '{seasonNumber}' was not found in the TMDB.")
                    : tmdbWatchProviders == null
                        ? EndpointHelper.SourceDataUnavailable("TV season", "the TMDB", $"{tmdbTvSeriesId}-{seasonNumber}", (tmdbWatchProviders, "TMDB watch providers"))
                        : cache.CacheJson(tvSeasonCacheKey, new TvSeasonViewModel(tmdbTvSeason, tmdbWatchProviders), isComplete: true);
            }
        )
        .WithSummary("TV Season")
        .WithDescription("Searches TMDB for detailed information on TV seasons.")
        .RequireAuthorization(ProgramConstants.LoggedInUsersOnlyPolicyName)
        .RequireAuthorization(ProgramConstants.SearchUsersOnlyPolicyName)
        .RequireRateLimiting(ProgramConstants.TokenRateLimiterPolicyName)
        .SourceFailuresAsBadGateway("TV season")
        .CachedByBrowser(ProgramConfig.BrowserCacheTimeForDetails);
    }
}
