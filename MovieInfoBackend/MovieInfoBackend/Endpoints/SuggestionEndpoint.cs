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
public class SuggestionEndpoint
{
    public const string CachePrefix = "suggestions-";

    public static void Map(WebApplication app)
    {
        app.MapGet($"{ApiRoutePrefix}/search", [Authorize]
        async (
                string searchQuery,
                ClaimsPrincipal user,
                [FromServices] SuggestionHttpClient suggestionHttpClient,
                [FromServices] IMemoryCache cache) =>
            {
                searchQuery = RequestTextHelper.WithoutLineBreaks(searchQuery);

                try
                {
                    string suggestionsCacheKey = CachePrefix + searchQuery;  // NOTE: We may not hit the cache that often for suggestions, but being a bit paranoid here to minimize impact

                    if (!cache.TryGetValue(suggestionsCacheKey, out IResult? suggestionViewModelsJson))
                    {
                        SuggestionsResponseDataModel? suggestionsResponse = await suggestionHttpClient.GetSuggestions(searchQuery);

                        List<SuggestionViewModel> suggestionViewModels = [];
                        if (suggestionsResponse == null || suggestionsResponse.Suggestions == null || suggestionsResponse.Suggestions.Length <= 0)
                        {
                            return Results.Json(suggestionViewModels);  // empty array, so the frontend can always parse the body as JSON
                        }

                        foreach (SuggestionDataModel suggestionDataModel in suggestionsResponse.Suggestions)
                        {
                            if (!suggestionDataModel.IsTitleOrPerson)
                            {
                                continue;
                            }

                            suggestionViewModels.Add(new SuggestionViewModel(suggestionDataModel));
                        }

                        string username = user?.Identity?.Name ?? "<no username found>";
                        AppLog.Here().Debug($"Username: {username}");
                        AppLog.Here().Debug($"Suggestions:\n\n{suggestionsResponse}\n\n");   // NOTE: Not destructuring using @ operator because Serilog doesn't let you configure output easily
                                                                                             // (and Seq doesn't support Azure Container Apps, so it's not used in this app)

                        suggestionViewModelsJson = Results.Json(suggestionViewModels);

                        MemoryCacheEntryOptions cacheEntryOptions = new MemoryCacheEntryOptions()
                            .SetSize(1)
                            .SetAbsoluteExpiration(TimeSpan.FromDays(1))
                            .SetSlidingExpiration(TimeSpan.FromHours(1));
                        cache.Set(suggestionsCacheKey, suggestionViewModelsJson, cacheEntryOptions);
                    }

                    return suggestionViewModelsJson;
                }
                catch (Exception e)
                {
                    string username = user.Identity?.Name ?? "<no username found>";

                    AppLog.Here().ForContext("Username", username)
                        .Error(e, $"An error occurred while processing the /search request '{searchQuery}'.");

                    throw;
                }
            }
        )
        .WithSummary("Search")
        .WithDescription("Searches IMDB for people, movies, and many other media types, and returns basic information on them.")
        .RequireAuthorization(ProgramConstants.LoggedInUsersOnlyPolicyName)
        .RequireAuthorization(ProgramConstants.SearchUsersOnlyPolicyName)
        .RequireRateLimiting(ProgramConstants.TokenRateLimiterPolicyName);
    }
}