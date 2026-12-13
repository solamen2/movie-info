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
public class PersonEndpoint
{
    public const string CachePrefix = "person-";

    public static void Map(WebApplication app)
    {
        app.MapGet($"{ApiRoutePrefix}/person", [Authorize]
        async (
                string? imdbId,
                int? tmdbId,
                ClaimsPrincipal user,
                [FromServices] SuggestionHttpClient suggestionHttpClient,
                [FromServices] TmdbHttpClient tmdbHttpClient,
                [FromServices] WikipediaHttpClient wikipediaHttpClient,
                [FromServices] OscarsHttpClient oscarsHttpClient,
                [FromServices] IMemoryCache cache) =>
            {
                imdbId = RequestTextHelper.WithoutLineBreaks(imdbId);
                IResult? personViewModelJson;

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
                            AppLog.Here().Debug($"Person IMDB ID for TMDB ID '{tmdbId}' was null!");
                            return Results.NotFound($"Person with TMDB ID '{tmdbId}' was not found in the TMDB, or has no IMDB ID.");
                        }
                    }

                    string personCacheKey = CachePrefix + imdbId;  // NOTE: We may not hit the cache that often for suggestions, but being a bit paranoid here to minimize impact

                    if (!cache.TryGetValue(personCacheKey, out personViewModelJson))
                    {
                        string username = user?.Identity?.Name ?? "<no username found>";
                        AppLog.Here().Debug($"Username: {username}");

                        Task<SuggestionViewModel?> suggestionTask = GetSuggestionViewModel(imdbId, suggestionHttpClient, cache);
                        Task<OscarsViewModel?> oscarsTask = GetOscarsViewModel(oscarsHttpClient);
                        int? tmdbPersonIdNullable = tmdbId ?? await GetTmdbId(imdbId, tmdbHttpClient);
                        if (tmdbPersonIdNullable == null)
                        {
                            AppLog.Here().Debug($"Person TMDB ID for search '{imdbId}' was null!");
                            return Results.NotFound($"Person for search '{imdbId}' was not found in the TMDB.");
                        }
                        int tmdbPersonId = tmdbPersonIdNullable.GetValueOrDefault();
                        Task<TmdbPersonResponseDataModel?> tmdbPersonTask = GetTmdbPersonResponseDataModel(tmdbPersonId, tmdbHttpClient);
                        Task<TmdbPersonMovieCreditsResponseDataModel?> tmdbPersonMovieCreditsTask = GetTmdbPersonMovieCreditsResponseDataModel(tmdbPersonId, tmdbHttpClient);
                        Task<TmdbPersonTvSeriesCreditsResponseDataModel?> tmdbPersonTvSeriesCreditsTask = GetTmdbPersonTvSeriesCreditsResponseDataModel(tmdbPersonId, tmdbHttpClient);
                        Task<TmdbPersonImagesResponseDataModel?> tmdbPersonImagesTask = GetTmdbPersonImagesResponseDataModel(tmdbPersonId, tmdbHttpClient);
                        // Wikipedia is searched by the name from the suggestion, so that lookup can only start once the suggestion is in
                        SuggestionViewModel? personSuggestionViewModel = await suggestionTask;
                        Task<string?> wikipediaLinkTask = GetWikipediaLink(personSuggestionViewModel?.Name, wikipediaHttpClient);

                        // NOTE: Strictly speaking, this is not needed, but it's a good marker for when all tasks have been started
                        await Task.WhenAll(oscarsTask, tmdbPersonTask, tmdbPersonMovieCreditsTask, tmdbPersonTvSeriesCreditsTask, tmdbPersonImagesTask, wikipediaLinkTask);

                        TmdbPersonResponseDataModel? tmdbPersonResponseDataModel = await tmdbPersonTask;
                        TmdbPersonMovieCreditsResponseDataModel? tmdbPersonMovieCreditsResponseDataModel = await tmdbPersonMovieCreditsTask;
                        TmdbPersonTvSeriesCreditsResponseDataModel? tmdbPersonTvSeriesCreditsResponseDataModel = await tmdbPersonTvSeriesCreditsTask;
                        TmdbPersonImagesResponseDataModel? tmdbPersonImagesResponseDataModel = await tmdbPersonImagesTask;
                        string? wikipediaLink = await wikipediaLinkTask;
                        OscarsViewModel? oscarsViewModel = await oscarsTask;

                        if (personSuggestionViewModel == null)
                        {
                            AppLog.Here().Debug($"Person SuggestionViewModel for search '{imdbId}' was null!");
                        }
                        if (tmdbPersonResponseDataModel == null)
                        {
                            AppLog.Here().Debug($"Person TmdbPersonMovieResponseDataModel for search '{imdbId}' and TMDB ID '{tmdbPersonId}' was null!");
                        }
                        if (tmdbPersonMovieCreditsResponseDataModel == null)
                        {
                            AppLog.Here().Debug($"Person TmdbPersonMovieCreditsResponseDataModel for search '{imdbId}' and TMDB ID '{tmdbPersonId}' was null!");
                        }
                        if (tmdbPersonTvSeriesCreditsResponseDataModel == null)
                        {
                            AppLog.Here().Debug($"Person TmdbPersonTvSeriesCreditsResponseDataModel for search '{imdbId}' and TMDB ID '{tmdbPersonId}' was null!");
                        }
                        if (tmdbPersonImagesResponseDataModel == null)
                        {
                            AppLog.Here().Debug($"Person TmdbPersonImagesResponseDataModel for search '{imdbId}' and TMDB ID '{tmdbPersonId}' was null!");
                        }
                        if (wikipediaLink == null)
                        {
                            AppLog.Here().Debug($"Person Wikipedia link for search '{imdbId}' was null!");
                        }
                        if (oscarsViewModel == null)
                        {
                            AppLog.Here().Warning($"Oscars data unavailable for the /person request '{imdbId}'.");
                        }

                        PersonViewModel personViewModel;
                        // Null checks all happened above, but there's no good way to let the compiler know about that, so recheck here
                        if (personSuggestionViewModel != null
                            && tmdbPersonResponseDataModel != null
                            && tmdbPersonMovieCreditsResponseDataModel != null
                            && tmdbPersonTvSeriesCreditsResponseDataModel != null
                            && tmdbPersonImagesResponseDataModel != null)
                        {
                            // Null only when the Oscars data is unavailable; a person without awards gets an empty list
                            List<OscarAwardViewModel>? personOscars =
                                oscarsViewModel == null ? null : OscarAwardsHelper.ForPerson(oscarsViewModel, personSuggestionViewModel.ItemID, personSuggestionViewModel.Name);

                            personViewModel = new PersonViewModel(personSuggestionViewModel,
                                                                  tmdbPersonResponseDataModel,
                                                                  tmdbPersonMovieCreditsResponseDataModel,
                                                                  tmdbPersonTvSeriesCreditsResponseDataModel,
                                                                  tmdbPersonImagesResponseDataModel,
                                                                  wikipediaLink,
                                                                  personOscars);
                        }
                        else
                        {
                            return EndpointResultsHelper.SourceDataUnavailable("person", "IMDB or the TMDB", imdbId);
                        }

                        personViewModelJson = Results.Json(personViewModel);

                        MemoryCacheEntryOptions cacheEntryOptions = new MemoryCacheEntryOptions()
                            .SetSize(1)
                            .SetAbsoluteExpiration(TimeSpan.FromDays(1))
                            .SetSlidingExpiration(TimeSpan.FromHours(1));
                        cache.Set(personCacheKey, personViewModelJson, cacheEntryOptions);
                    }  // end cache block
                }
                catch (Exception e)
                {
                    string username = user.Identity?.Name ?? "<no username found>";

                    AppLog.Here().ForContext("Username", username)
                        .Error(e, $"An error occurred while processing the /person request '{imdbId}'.");

                    throw;
                }

                return personViewModelJson;
            }
        )
        .WithSummary("Person")
        .WithDescription("Searches IMDB, TMDB, Wikipedia, and the Academy Awards for detailed information on people, looked up by IMDB ID or by TMDB ID.")
        .RequireAuthorization(ProgramConstants.LoggedInUsersOnlyPolicyName)
        .RequireAuthorization(ProgramConstants.SearchUsersOnlyPolicyName)
        .RequireRateLimiting(ProgramConstants.TokenRateLimiterPolicyName);
    }

    public static async Task<SuggestionViewModel?> GetSuggestionViewModel(string imdbId, SuggestionHttpClient suggestionHttpClient, IMemoryCache cache)
    {
        string personSuggestionCacheKey = SuggestionEndpoint.CachePrefix + imdbId;  // NOTE: We may not hit the cache that often for suggestions, but being a bit paranoid here to minimize impact

        if (!cache.TryGetValue(personSuggestionCacheKey, out SuggestionViewModel? personSuggestionViewModel))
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
                AppLog.Here().Warning($"Person suggestions for '{imdbId}' did not contain that IMDB ID.");
                return null;
            }
            personSuggestionViewModel = new SuggestionViewModel(suggestionDataModel);

            MemoryCacheEntryOptions cacheEntryOptions = new MemoryCacheEntryOptions()
                .SetSize(1)
                .SetAbsoluteExpiration(TimeSpan.FromDays(1))
                .SetSlidingExpiration(TimeSpan.FromHours(1));
            cache.Set(personSuggestionCacheKey, personSuggestionViewModel, cacheEntryOptions);
        }
        return personSuggestionViewModel;
    }

    // Null when the dataset couldn't be downloaded or parsed, which the callers treat as the Oscars being unavailable
    // rather than as an error
    public static async Task<OscarsViewModel?> GetOscarsViewModel(OscarsHttpClient oscarsHttpClient)
    {
        OscarsViewModel? oscarsViewModel;
        try
        {
            oscarsViewModel = await oscarsHttpClient.GetOscars();
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or Polly.CircuitBreaker.BrokenCircuitException)
        {
            AppLog.Here().Warning(e, "Downloading the Academy Awards data failed.");
            return null;
        }

        if (oscarsViewModel == null)
        {
            AppLog.Here().Warning("Oscars data unavailable: the Academy Awards dataset could not be downloaded or parsed.");
        }
        else
        {
            AppLog.Here().Debug($"Oscars ceremonies: {oscarsViewModel.Years.Count}");
        }

        return oscarsViewModel;
    }

    public static async Task<string?> GetImdbId(int tmdbId, TmdbHttpClient tmdbHttpClient, IMemoryCache cache)
    {
        string imdbIdCacheKey = $"{CachePrefix}imdb-{tmdbId}";

        if (!cache.TryGetValue(imdbIdCacheKey, out string? imdbId) || imdbId == null)
        {
            TmdbPersonExternalIdsResponseDataModel? externalIdsResponseDataModel = await tmdbHttpClient.GetPersonExternalIds(tmdbId);
            if (externalIdsResponseDataModel == null || string.IsNullOrEmpty(externalIdsResponseDataModel.ImdbId))
            {
                return null;
            }

            AppLog.Here().Debug($"TMDB person external IDs response:\n\n{externalIdsResponseDataModel}\n\n");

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
        if (tmdbIdResponseDataModel == null || tmdbIdResponseDataModel.PersonResults == null || tmdbIdResponseDataModel.PersonResults.Length <= 0)
        {
            return null;
        }

        AppLog.Here().Debug($"TMDB person find by IMDB Id response:\n\n{tmdbIdResponseDataModel}\n\n");

        return tmdbIdResponseDataModel.PersonResults[0].TmdbId;
    }

    public static async Task<TmdbPersonResponseDataModel?> GetTmdbPersonResponseDataModel(int tmdbId, TmdbHttpClient tmdbHttpClient)
    {
        TmdbPersonResponseDataModel? tmdbPersonResponseDataModel = await tmdbHttpClient.GetPerson(tmdbId);
        if (tmdbPersonResponseDataModel == null)
        {
            return null;
        }

        AppLog.Here().Debug($"TMDB person details response:\n\n{tmdbPersonResponseDataModel}\n\n");

        return tmdbPersonResponseDataModel;
    }

    public static async Task<TmdbPersonMovieCreditsResponseDataModel?> GetTmdbPersonMovieCreditsResponseDataModel(int tmdbId, TmdbHttpClient tmdbHttpClient)
    {
        TmdbPersonMovieCreditsResponseDataModel? tmdbPersonMovieCreditsResponseDataModel = await tmdbHttpClient.GetPersonMovieCredits(tmdbId);
        if (tmdbPersonMovieCreditsResponseDataModel == null)
        {
            return null;
        }

        AppLog.Here().Debug($"TMDB person movie credits response:\n\n{tmdbPersonMovieCreditsResponseDataModel}\n\n");

        return tmdbPersonMovieCreditsResponseDataModel;
    }

    public static async Task<TmdbPersonTvSeriesCreditsResponseDataModel?> GetTmdbPersonTvSeriesCreditsResponseDataModel(int tmdbId, TmdbHttpClient tmdbHttpClient)
    {
        TmdbPersonTvSeriesCreditsResponseDataModel? tmdbPersonTvSeriesCreditsResponseDataModel = await tmdbHttpClient.GetPersonTvSeriesCredits(tmdbId);
        if (tmdbPersonTvSeriesCreditsResponseDataModel == null)
        {
            return null;
        }

        AppLog.Here().Debug($"TMDB person TV series credits response:\n\n{tmdbPersonTvSeriesCreditsResponseDataModel}\n\n");

        return tmdbPersonTvSeriesCreditsResponseDataModel;
    }

    public static async Task<TmdbPersonImagesResponseDataModel?> GetTmdbPersonImagesResponseDataModel(int tmdbId, TmdbHttpClient tmdbHttpClient)
    {
        TmdbPersonImagesResponseDataModel? tmdbPersonImagesResponseDataModel = await tmdbHttpClient.GetPersonImages(tmdbId);
        if (tmdbPersonImagesResponseDataModel == null)
        {
            return null;
        }

        AppLog.Here().Debug($"TMDB person images response:\n\n{tmdbPersonImagesResponseDataModel}\n\n");

        return tmdbPersonImagesResponseDataModel;
    }

    // Returns the person's Wikipedia page link, "" when Wikipedia has no page for them, or null when the lookup failed (or had no name to search for)
    public static async Task<string?> GetWikipediaLink(string? name, WikipediaHttpClient wikipediaHttpClient)
    {
        if (name == null)
        {
            return null;
        }

        string? wikipediaLink = await wikipediaHttpClient.GetPersonLink(name);
        if (wikipediaLink == null)
        {
            return null;
        }

        AppLog.Here().Debug($"Wikipedia person link response:\n\n{wikipediaLink}\n\n");

        return wikipediaLink;
    }
}