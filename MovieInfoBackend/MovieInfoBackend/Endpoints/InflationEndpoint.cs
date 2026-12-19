using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using MovieInfoBackend.DataModels;
using MovieInfoBackend.Helpers;
using static MovieInfoBackend.Helpers.ProgramConstants;  // for ApiRoutePrefix
using JsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;  // not the one of the same name in Microsoft.AspNetCore.Mvc

namespace MovieInfoBackend.Endpoints;

public class InflationEndpoint
{
    public static void Map(WebApplication app)
    {
        app.MapGet($"{ApiRoutePrefix}/inflation", [Authorize]
        async (
                [FromServices] InflationHttpClient inflationHttpClient,
                [FromServices] IOptions<JsonOptions> jsonOptions,
                CancellationToken cancellationToken) =>  // cancelled when the caller goes away
            {
                // Null when there are no series because either couldn't be downloaded or parsed, which is the inflation data being unavailable rather than an error
                InflationDataModel? inflationDataModel = await inflationHttpClient.GetInflation(cancellationToken);
                if (inflationDataModel == null)
                {
                    AppLog.Here().Warning("Inflation data unavailable: the BLS Consumer Price Index series could not be downloaded or parsed.");
                    return Results.Problem(detail: "The inflation data could not be loaded.", statusCode: StatusCodes.Status503ServiceUnavailable);
                }

                return EndpointHelper.JsonSerializedOnce(inflationDataModel, inflationDataModel, jsonOptions.Value.SerializerOptions);
            }
        )
        .WithSummary("Inflation")
        .WithDescription("The Consumer Price Index series (from the Bureau of Labor Statistics) that movie budgets and revenues are adjusted for inflation with.")
        .RequireAuthorization(ProgramConstants.LoggedInUsersOnlyPolicyName)
        .RequireAuthorization(ProgramConstants.SearchUsersOnlyPolicyName)
        .RequireRateLimiting(ProgramConstants.TokenRateLimiterPolicyName)
        .CachedByBrowser(ProgramConfig.BrowserCacheTimeForLists);
    }
}
