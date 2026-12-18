using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieInfoBackend.DataModels;
using MovieInfoBackend.Helpers;
using static MovieInfoBackend.Helpers.ProgramConstants;  // for ApiRoutePrefix
using System.Diagnostics.CodeAnalysis;

namespace MovieInfoBackend.Endpoints;

[ExcludeFromCodeCoverage]
public class InflationEndpoint
{
    public static void Map(WebApplication app)
    {
        app.MapGet($"{ApiRoutePrefix}/inflation", [Authorize]
        async ([FromServices] InflationHttpClient inflationHttpClient) =>
            {
                // Null when either series couldn't be downloaded or parsed, which is the inflation data being unavailable rather than an error
                InflationDataModel? inflationDataModel = await EndpointHelper.OrNullOnFailure(inflationHttpClient.GetInflation, "Downloading the inflation data");
                if (inflationDataModel == null)
                {
                    AppLog.Here().Warning("Inflation data unavailable: the BLS Consumer Price Index series could not be downloaded or parsed.");
                    return Results.Problem(detail: "The inflation data could not be loaded.", statusCode: StatusCodes.Status503ServiceUnavailable);
                }

                return Results.Json(inflationDataModel);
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
