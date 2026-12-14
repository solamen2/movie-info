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
                [FromServices] IMemoryCache cache) =>
            {
                string tvEpisodeCacheKey = $"{CachePrefix}-{tmdbTvSeriesId}-{seasonNumber}-{episodeNumber}";
                if (cache.TryGetValue(tvEpisodeCacheKey, out IResult? cachedTvEpisode) && cachedTvEpisode != null)
                {
                    return cachedTvEpisode;
                }

                Task<TmdbTvEpisodeResponseDataModel?> tmdbTvEpisodeTask = tmdbHttpClient.GetTvEpisode(tmdbTvSeriesId, seasonNumber, episodeNumber);
                Task<TmdbTvEpisodeCreditsResponseDataModel?> tmdbCreditsTask = tmdbHttpClient.GetTvEpisodeCredits(tmdbTvSeriesId, seasonNumber, episodeNumber);
                // The OMDB knows an episode by its IMDB ID, which the TMDB has (for most episodes)
                string? imdbId = (await tmdbHttpClient.GetTvEpisodeExternalIds(tmdbTvSeriesId, seasonNumber, episodeNumber))?.ImdbId;
                Task<OmdbResponseDataModel?> omdbTask = string.IsNullOrEmpty(imdbId) ? Task.FromResult<OmdbResponseDataModel?>(null) : omdbHttpClient.GetMedia(imdbId);
                await Task.WhenAll(tmdbTvEpisodeTask, tmdbCreditsTask, omdbTask);

                TmdbTvEpisodeResponseDataModel? tmdbTvEpisode = await tmdbTvEpisodeTask;
                TmdbTvEpisodeCreditsResponseDataModel? tmdbCredits = await tmdbCreditsTask;
                if (tmdbTvEpisode == null)
                {
                    return Results.NotFound($"TV episode for search with TV series ID '{tmdbTvSeriesId}', seasonNumber '{seasonNumber}', and episode number '{episodeNumber}' was not found in the TMDB.");
                }
                if (tmdbCredits == null)
                {
                    return EndpointHelper.SourceDataUnavailable("TV episode", "the TMDB", $"{tmdbTvSeriesId}-{seasonNumber}-{episodeNumber}", (tmdbCredits, "TMDB credits"));
                }

                // The OMDB's data is an extra (it lacks many episodes), which the page does without
                return cache.CacheJson(tvEpisodeCacheKey, new TvEpisodeViewModel(await omdbTask ?? OmdbResponseDataModel.GetEmptyOmdbResponseDataModel(), tmdbTvEpisode, tmdbCredits));
            }
        )
        .WithSummary("TV Episode")
        .WithDescription("Searches TMDB and OMDB for detailed information on TV episodes.")
        .RequireAuthorization(ProgramConstants.LoggedInUsersOnlyPolicyName)
        .RequireAuthorization(ProgramConstants.SearchUsersOnlyPolicyName)
        .RequireRateLimiting(ProgramConstants.TokenRateLimiterPolicyName);
    }
}
