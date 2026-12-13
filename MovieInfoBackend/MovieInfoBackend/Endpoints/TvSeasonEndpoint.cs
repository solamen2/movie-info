using System.Security.Claims;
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
                ClaimsPrincipal user,
                [FromServices] TmdbHttpClient tmdbHttpClient,
                [FromServices] IMemoryCache cache) =>
            {
                IResult? tvSeasonViewModelJson;

                try
                {
                    // NOTE: We may not hit the cache that often, but being a bit paranoid here to minimize impact
                    string tvSeasonCacheKey = $"{CachePrefix}-{tmdbTvSeriesId}-{seasonNumber}";

                    if (!cache.TryGetValue(tvSeasonCacheKey, out tvSeasonViewModelJson))
                    {
                        string username = user?.Identity?.Name ?? "<no username found>";
                        AppLog.Here().Debug($"Username: {username}");

                        Task<TmdbTvSeasonResponseDataModel?> tmdbTvSeasonTask = GetTmdbTvSeasonResponseDataModel(tmdbTvSeriesId, seasonNumber, tmdbHttpClient);
                        Task<TmdbWatchProvidersResponseDataModel?> tmdbTvSeasonWatchProvidersTask = GetWatchProvidersResponseDataModel(tmdbTvSeriesId, seasonNumber, tmdbHttpClient);

                        // NOTE: Strictly speaking, this is not needed, but it's a good marker for when all tasks have been started
                        await Task.WhenAll(tmdbTvSeasonTask, tmdbTvSeasonWatchProvidersTask);

                        TmdbTvSeasonResponseDataModel? tmdbTvSeasonResponseDataModel = await tmdbTvSeasonTask;
                        TmdbWatchProvidersResponseDataModel? tmdbTvSeasonWatchProvidersResponseDataModel = await tmdbTvSeasonWatchProvidersTask;

                        if (tmdbTvSeasonResponseDataModel == null)
                        {
                            AppLog.Here().Debug($"TV season TmdbTvSeasonResponseDataModel for search with TMDB TV series ID '{tmdbTvSeriesId}' and seasonNumber '{seasonNumber}' was null!");
                            return Results.NotFound($"TV season for search with TV series ID '{tmdbTvSeriesId}' and seasonNumber '{seasonNumber}' was not found in the TMDB.");
                        }
                        if (tmdbTvSeasonWatchProvidersResponseDataModel == null)
                        {
                            AppLog.Here().Debug($"TV season TmdbWatchProvidersResponseDataModel for search with TMDB TV series ID '{tmdbTvSeriesId}' and seasonNumber '{seasonNumber}' was null!");
                        }

                        TvSeasonViewModel tvSeasonViewModel;
                        // Null checks all happened above, but there's no good way to let the compiler know about that, so recheck here
                        if (tmdbTvSeasonResponseDataModel != null
                            && tmdbTvSeasonWatchProvidersResponseDataModel != null)
                        {
                            tvSeasonViewModel = new TvSeasonViewModel(tmdbTvSeasonResponseDataModel,
                                                                      tmdbTvSeasonWatchProvidersResponseDataModel);
                        }
                        else
                        {
                            return EndpointResultsHelper.SourceDataUnavailable("TV season", "the TMDB", $"{tmdbTvSeriesId}-{seasonNumber}");
                        }

                        tvSeasonViewModelJson = Results.Json(tvSeasonViewModel);

                        MemoryCacheEntryOptions cacheEntryOptions = new MemoryCacheEntryOptions()
                            .SetSize(1)
                            .SetAbsoluteExpiration(TimeSpan.FromDays(1))
                            .SetSlidingExpiration(TimeSpan.FromHours(1));
                        cache.Set(tvSeasonCacheKey, tvSeasonViewModelJson, cacheEntryOptions);
                    }  // end cache block
                }
                catch (Exception e)
                {
                    string username = user.Identity?.Name ?? "<no username found>";

                    AppLog.Here().ForContext("Username", username)
                        .Error(e, $"An error occurred while processing the /tvseason request with TMDB TV series ID '{tmdbTvSeriesId}' and seasonNumber '{seasonNumber}'.");

                    throw;
                }

                return tvSeasonViewModelJson;
            }
        )
        .WithSummary("TV Season")
        .WithDescription("Searches TMDB for detailed information on TV seasons.")
        .RequireAuthorization(ProgramConstants.LoggedInUsersOnlyPolicyName)
        .RequireAuthorization(ProgramConstants.SearchUsersOnlyPolicyName)
        .RequireRateLimiting(ProgramConstants.TokenRateLimiterPolicyName);
    }

    public static async Task<TmdbTvSeasonResponseDataModel?> GetTmdbTvSeasonResponseDataModel(int tmdbTvSeriesId, int seasonNumber, TmdbHttpClient tmdbHttpClient)
    {
        TmdbTvSeasonResponseDataModel? tmdbTvSeasonResponseDataModel = await tmdbHttpClient.GetTvSeason(tmdbTvSeriesId, seasonNumber);
        if (tmdbTvSeasonResponseDataModel == null)
        {
            return null;
        }

        AppLog.Here().Debug($"TMDB TV season details response:\n\n{tmdbTvSeasonResponseDataModel}\n\n");

        return tmdbTvSeasonResponseDataModel;
    }

    public static async Task<TmdbWatchProvidersResponseDataModel?> GetWatchProvidersResponseDataModel(int tmdbTvSeriesId, int seasonNumber, TmdbHttpClient tmdbHttpClient)
    {
        TmdbWatchProvidersResponseDataModel? tmdbTvSeasonWatchProvidersResponseDataModel = await tmdbHttpClient.GetTvSeasonWatchProviders(tmdbTvSeriesId, seasonNumber);
        if (tmdbTvSeasonWatchProvidersResponseDataModel == null)
        {
            return null;
        }

        AppLog.Here().Debug($"TMDB TV season watch providers response:\n\n{tmdbTvSeasonWatchProvidersResponseDataModel}\n\n");

        return tmdbTvSeasonWatchProvidersResponseDataModel;
    }
}