using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using MovieInfoBackend.DataModels;
using MovieInfoBackend.Helpers;
using static MovieInfoBackend.Helpers.ProgramConstants;  // for ApiRoutePrefix
using MovieInfoBackend.ViewModels;
using System.Diagnostics.CodeAnalysis;

namespace MovieInfoBackend.Endpoints;

[ExcludeFromCodeCoverage]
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
                [FromServices] IMemoryCache cache) =>
            {
                string tvSeasonCacheKey = $"{CachePrefix}-{tmdbTvSeriesId}-{seasonNumber}";
                if (cache.TryGetValue(tvSeasonCacheKey, out IResult? cachedTvSeason) && cachedTvSeason != null)
                {
                    return cachedTvSeason;
                }

                Task<TmdbTvSeasonResponseDataModel?> tmdbTvSeasonTask = tmdbHttpClient.GetTvSeason(tmdbTvSeriesId, seasonNumber);
                Task<TmdbWatchProvidersResponseDataModel?> tmdbWatchProvidersTask = tmdbHttpClient.GetTvSeasonWatchProviders(tmdbTvSeriesId, seasonNumber);
                await Task.WhenAll(tmdbTvSeasonTask, tmdbWatchProvidersTask);

                TmdbTvSeasonResponseDataModel? tmdbTvSeason = await tmdbTvSeasonTask;
                TmdbWatchProvidersResponseDataModel? tmdbWatchProviders = await tmdbWatchProvidersTask;

                return tmdbTvSeason == null
                    ? Results.NotFound($"TV season for search with TV series ID '{tmdbTvSeriesId}' and seasonNumber '{seasonNumber}' was not found in the TMDB.")
                    : tmdbWatchProviders == null
                        ? EndpointHelper.SourceDataUnavailable("TV season", "the TMDB", $"{tmdbTvSeriesId}-{seasonNumber}", (tmdbWatchProviders, "TMDB watch providers"))
                        : cache.CacheJson(tvSeasonCacheKey, new TvSeasonViewModel(tmdbTvSeason, tmdbWatchProviders));
            }
        )
        .WithSummary("TV Season")
        .WithDescription("Searches TMDB for detailed information on TV seasons.")
        .RequireAuthorization(ProgramConstants.LoggedInUsersOnlyPolicyName)
        .RequireAuthorization(ProgramConstants.SearchUsersOnlyPolicyName)
        .RequireRateLimiting(ProgramConstants.TokenRateLimiterPolicyName);
    }
}
