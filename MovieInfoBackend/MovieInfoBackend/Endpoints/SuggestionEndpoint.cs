using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using MovieInfoBackend.DataModels;
using MovieInfoBackend.Helpers;
using static MovieInfoBackend.Helpers.ProgramConstants;  // for ApiRoutePrefix
using MovieInfoBackend.ViewModels;

namespace MovieInfoBackend.Endpoints;

public class SuggestionEndpoint
{
    public const string CachePrefix = "suggestions-";
    public const string ItemCachePrefix = "suggestion-";

    public static void Map(WebApplication app)
    {
        app.MapGet($"{ApiRoutePrefix}/search", [Authorize]
        async (
                string searchQuery,
                [FromServices] SuggestionHttpClient suggestionHttpClient,
                [FromServices] IMemoryCache cache,
                CancellationToken cancellationToken) =>  // cancelled when the caller goes away, which ends the lookup
            {
                searchQuery = RequestTextHelper.WithoutLineBreaks(searchQuery);

                string suggestionsCacheKey = CachePrefix + searchQuery;
                if (cache.TryGetValue(suggestionsCacheKey, out IResult? cachedSuggestions) && cachedSuggestions != null)
                {
                    return cachedSuggestions;
                }

                SuggestionsResponseDataModel? suggestionsResponse = await suggestionHttpClient.GetSuggestions(searchQuery, cancellationToken);
                if (suggestionsResponse?.Suggestions is not { Length: > 0 })
                {
                    // IMDB found nothing: an empty array, so the frontend can always parse the body as JSON. (When IMDB
                    // doesn't answer, or answers with an error, the search fails instead: see SourceFailuresAsBadGateway.)
                    return Results.Json(Array.Empty<SuggestionViewModel>());
                }

                return cache.CacheJson(suggestionsCacheKey, suggestionsResponse.Suggestions
                    .Where(suggestionDataModel => suggestionDataModel.IsTitleOrPerson)
                    .Select(suggestionDataModel => new SuggestionViewModel(suggestionDataModel))
                    .ToList(), isComplete: true);
            }
        )
        .WithSummary("Search")
        .WithDescription("Searches IMDB for people, movies, and many other media types, and returns basic information on them.")
        .RequireAuthorization(ProgramConstants.LoggedInUsersOnlyPolicyName)
        .RequireAuthorization(ProgramConstants.SearchUsersOnlyPolicyName)
        .RequireRateLimiting(ProgramConstants.TokenRateLimiterPolicyName)
        .SourceFailuresAsBadGateway("search");
    }

    // The suggestion for the movie, TV series or person with the given IMDB ID, which is where its name, year and
    // picture come from: IMDB is searched for the ID itself. Null when IMDB's answer has nothing for that ID.
    public static async Task<SuggestionViewModel?> GetSuggestionViewModel(string imdbId, SuggestionHttpClient suggestionHttpClient, IMemoryCache cache, CancellationToken cancellationToken)
    {
        string suggestionCacheKey = ItemCachePrefix + imdbId;

        if (!cache.TryGetValue(suggestionCacheKey, out SuggestionViewModel? suggestionViewModel) || suggestionViewModel == null)
        {
            SuggestionDataModel? suggestionDataModel = (await suggestionHttpClient.GetSuggestions(imdbId, cancellationToken))?.FindByItemId(imdbId);
            if (suggestionDataModel == null)
            {
                return null;
            }
            suggestionViewModel = cache.SetForADay(suggestionCacheKey, new SuggestionViewModel(suggestionDataModel));
        }

        return suggestionViewModel;
    }
}
