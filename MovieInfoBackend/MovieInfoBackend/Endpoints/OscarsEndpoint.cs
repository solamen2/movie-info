using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using MovieInfoBackend.Helpers;
using static MovieInfoBackend.Helpers.ProgramConstants;  // for ApiRoutePrefix
using MovieInfoBackend.ViewModels;
using JsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;  // not the one of the same name in Microsoft.AspNetCore.Mvc

namespace MovieInfoBackend.Endpoints;

public class OscarsEndpoint
{
    public static void Map(WebApplication app)
    {
        app.MapGet($"{ApiRoutePrefix}/oscars", [Authorize]
        async (
                [FromServices] OscarsHttpClient oscarsHttpClient,
                [FromServices] IOptions<JsonOptions> jsonOptions,
                CancellationToken cancellationToken) =>  // cancelled when the caller goes away
            {
                OscarsViewModel? oscarsViewModel = await GetOscarsViewModel(oscarsHttpClient, cancellationToken);

                return oscarsViewModel == null
                    ? Results.Problem(detail: "The Academy Awards data could not be loaded.", statusCode: StatusCodes.Status503ServiceUnavailable)
                    : EndpointHelper.JsonSerializedOnce(oscarsViewModel, oscarsViewModel.Years, jsonOptions.Value.SerializerOptions);
            }
        )
        .WithSummary("Oscars")
        .WithDescription("Lists the Academy Award winners and nominees of every ceremony, by year.")
        .RequireAuthorization(ProgramConstants.LoggedInUsersOnlyPolicyName)
        .RequireAuthorization(ProgramConstants.SearchUsersOnlyPolicyName)
        .RequireRateLimiting(ProgramConstants.TokenRateLimiterPolicyName)
        .CachedByBrowser(ProgramConfig.BrowserCacheTimeForLists);
    }

    // Null when there is no dataset because it couldn't be downloaded or parsed (which is logged), which the callers
    // treat as the Oscars being unavailable rather than as an error. (Also used for the awards of a movie and of a person.)
    public static async Task<OscarsViewModel?> GetOscarsViewModel(OscarsHttpClient oscarsHttpClient, CancellationToken cancellationToken)
    {
        OscarsViewModel? oscarsViewModel = await oscarsHttpClient.GetOscars(cancellationToken);
        if (oscarsViewModel == null)
        {
            AppLog.Here().Warning("Oscars data unavailable: the Academy Awards dataset could not be downloaded or parsed.");
        }

        return oscarsViewModel;
    }
}
