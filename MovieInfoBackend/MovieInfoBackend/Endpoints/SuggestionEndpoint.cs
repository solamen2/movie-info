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
                [FromServices] IMemoryCache cache) =>
            {
                searchQuery = RequestTextHelper.WithoutLineBreaks(searchQuery);

                string suggestionsCacheKey = CachePrefix + searchQuery;
                if (cache.TryGetValue(suggestionsCacheKey, out IResult? cachedSuggestions) && cachedSuggestions != null)
                {
                    return cachedSuggestions;
                }

                SuggestionsResponseDataModel? suggestionsResponse = await suggestionHttpClient.GetSuggestions(searchQuery);
                if (suggestionsResponse?.Suggestions is not { Length: > 0 })
                {
                    // An empty array, so the frontend can always parse the body as JSON. Not cached: IMDB may just not have answered.
                    return Results.Json(Array.Empty<SuggestionViewModel>());
                }

                return cache.CacheJson(suggestionsCacheKey, suggestionsResponse.Suggestions
                    .Where(suggestionDataModel => suggestionDataModel.IsTitleOrPerson)
                    .Select(suggestionDataModel => new SuggestionViewModel(suggestionDataModel))
                    .ToList());
            }
        )
        .WithSummary("Search")
        .WithDescription("Searches IMDB for people, movies, and many other media types, and returns basic information on them.")
        .RequireAuthorization(ProgramConstants.LoggedInUsersOnlyPolicyName)
        .RequireAuthorization(ProgramConstants.SearchUsersOnlyPolicyName)
        .RequireRateLimiting(ProgramConstants.TokenRateLimiterPolicyName);
    }

    // The suggestion for the movie, TV series or person with the given IMDB ID, which is where its name, year and
    // picture come from: IMDB is searched for the ID itself. Null when IMDB gave no answer, or none for that ID.
    public static async Task<SuggestionViewModel?> GetSuggestionViewModel(string imdbId, SuggestionHttpClient suggestionHttpClient, IMemoryCache cache)
    {
        string suggestionCacheKey = ItemCachePrefix + imdbId;

        if (!cache.TryGetValue(suggestionCacheKey, out SuggestionViewModel? suggestionViewModel) || suggestionViewModel == null)
        {
            SuggestionDataModel? suggestionDataModel = (await suggestionHttpClient.GetSuggestions(imdbId))?.FindByItemId(imdbId);
            if (suggestionDataModel == null)
            {
                return null;
            }
            suggestionViewModel = cache.SetForADay(suggestionCacheKey, new SuggestionViewModel(suggestionDataModel));
        }

        return suggestionViewModel;
    }
}
