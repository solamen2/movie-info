using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using MovieInfoBackend.DataModels;
using MovieInfoBackend.Helpers;
using static MovieInfoBackend.Helpers.ProgramConstants;  // for ApiRoutePrefix
using MovieInfoBackend.ViewModels;

namespace MovieInfoBackend.Endpoints;

public class TvEpisodeEndpoint
{
    public const string CachePrefix = "tv_episode-";

    public static void Map(WebApplication app)
    {
        app.MapGet($"{ApiRoutePrefix}/tvepisode", [Authorize]
        async (
                int tmdbTvSeriesId,
                int seasonNumber,
                int episodeNumber,
                [FromServices] OmdbHttpClient omdbHttpClient,
                [FromServices] TmdbHttpClient tmdbHttpClient,
                [FromServices] IMemoryCache cache,
                CancellationToken cancellationToken) =>  // cancelled when the caller goes away, which ends the lookups
            {
                string tvEpisodeCacheKey = $"{CachePrefix}-{tmdbTvSeriesId}-{seasonNumber}-{episodeNumber}";
                if (cache.TryGetValue(tvEpisodeCacheKey, out IResult? cachedTvEpisode) && cachedTvEpisode != null)
                {
                    return cachedTvEpisode;
                }

                // One call: the credits and the external IDs come with the episode (see TmdbHttpClient.GetTvEpisode)
                TmdbTvEpisodeResponseDataModel? tmdbTvEpisode = await tmdbHttpClient.GetTvEpisode(tmdbTvSeriesId, seasonNumber, episodeNumber, cancellationToken);
                TmdbTvEpisodeCreditsResponseDataModel? tmdbCredits = tmdbTvEpisode?.Credits;
                // The OMDB knows an episode by its IMDB ID, which the TMDB has (for most episodes). Its data is an extra
                // (it lacks many episodes), which the page does without: empty when there is none, null when the lookup failed.
                string? imdbId = tmdbTvEpisode?.ExternalIds?.ImdbId;
                OmdbResponseDataModel? omdb = string.IsNullOrEmpty(imdbId)
                    ? OmdbResponseDataModel.GetEmptyOmdbResponseDataModel()
                    : await MovieEndpoint.GetOmdbData(imdbId, omdbHttpClient, cancellationToken);

                return tmdbTvEpisode == null
                    ? Results.NotFound($"TV episode for search with TV series ID '{tmdbTvSeriesId}', seasonNumber '{seasonNumber}', and episode number '{episodeNumber}' was not found in the TMDB.")
                    : tmdbCredits == null
                        ? EndpointHelper.SourceDataUnavailable("TV episode", "the TMDB", $"{tmdbTvSeriesId}-{seasonNumber}-{episodeNumber}", (tmdbCredits, "TMDB credits"))
                        : cache.CacheJson(tvEpisodeCacheKey, new TvEpisodeViewModel(omdb ?? OmdbResponseDataModel.GetEmptyOmdbResponseDataModel(), tmdbTvEpisode, tmdbCredits),
                                          isComplete: omdb != null);
            }
        )
        .WithSummary("TV Episode")
        .WithDescription("Searches TMDB and OMDB for detailed information on TV episodes.")
        .RequireAuthorization(ProgramConstants.LoggedInUsersOnlyPolicyName)
        .RequireAuthorization(ProgramConstants.SearchUsersOnlyPolicyName)
        .RequireRateLimiting(ProgramConstants.TokenRateLimiterPolicyName)
        .SourceFailuresAsBadGateway("TV episode")
        .CachedByBrowser(ProgramConfig.BrowserCacheTimeForDetails);
    }
}
