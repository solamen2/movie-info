using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using MovieInfoBackend.Helpers;
using static MovieInfoBackend.Helpers.ProgramConstants;  // for ApiRoutePrefix
using MovieInfoBackend.ViewModels;
using JsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;  // not the one of the same name in Microsoft.AspNetCore.Mvc

namespace MovieInfoBackend.Endpoints;

public class AspectRatiosEndpoint
{
    // The same list for every request, for as long as the app runs
    private static readonly List<AspectRatioViewModel> AspectRatios = AspectRatiosHelper.All();

    public static void Map(WebApplication app)
    {
        app.MapGet($"{ApiRoutePrefix}/aspectratios", [Authorize]
        ([FromServices] IOptions<JsonOptions> jsonOptions) => EndpointHelper.JsonSerializedOnce(AspectRatios, AspectRatios, jsonOptions.Value.SerializerOptions)
        )
        .WithSummary("Aspect Ratios")
        .WithDescription("Lists every aspect ratio the app has a name or description for, narrowest first (see AspectRatiosHelper).")
        .RequireAuthorization(ProgramConstants.LoggedInUsersOnlyPolicyName)
        .RequireAuthorization(ProgramConstants.SearchUsersOnlyPolicyName)
        .RequireRateLimiting(ProgramConstants.TokenRateLimiterPolicyName)
        .CachedByBrowser(ProgramConfig.BrowserCacheTimeForLists);
    }
}
