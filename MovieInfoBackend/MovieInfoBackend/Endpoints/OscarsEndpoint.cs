using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieInfoBackend.Helpers;
using static MovieInfoBackend.Helpers.ProgramConstants;  // for ApiRoutePrefix
using MovieInfoBackend.ViewModels;
using System.Diagnostics.CodeAnalysis;

namespace MovieInfoBackend.Endpoints;

[ExcludeFromCodeCoverage]
public class OscarsEndpoint
{
    public static void Map(WebApplication app)
    {
        app.MapGet($"{ApiRoutePrefix}/oscars", [Authorize]
        async ([FromServices] OscarsHttpClient oscarsHttpClient) =>
            {
                OscarsViewModel? oscarsViewModel = await GetOscarsViewModel(oscarsHttpClient);

                return oscarsViewModel == null
                    ? Results.Problem(detail: "The Academy Awards data could not be loaded.", statusCode: StatusCodes.Status503ServiceUnavailable)
                    : Results.Json(oscarsViewModel.Years);
            }
        )
        .WithSummary("Oscars")
        .WithDescription("Lists the Academy Award winners and nominees of every ceremony, by year.")
        .RequireAuthorization(ProgramConstants.LoggedInUsersOnlyPolicyName)
        .RequireAuthorization(ProgramConstants.SearchUsersOnlyPolicyName)
        .RequireRateLimiting(ProgramConstants.TokenRateLimiterPolicyName)
        .CachedByBrowser(ProgramConfig.BrowserCacheTimeForLists);
    }

    // Null when the dataset couldn't be downloaded or parsed (which is logged), which the callers treat as the Oscars
    // being unavailable rather than as an error. (Also used for the awards of a movie and of a person.)
    public static async Task<OscarsViewModel?> GetOscarsViewModel(OscarsHttpClient oscarsHttpClient)
    {
        OscarsViewModel? oscarsViewModel = await EndpointHelper.OrNullOnFailure(oscarsHttpClient.GetOscars, "Downloading the Academy Awards data");
        if (oscarsViewModel == null)
        {
            AppLog.Here().Warning("Oscars data unavailable: the Academy Awards dataset could not be downloaded or parsed.");
        }

        return oscarsViewModel;
    }
}
