using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MovieInfoBackend.Auth;
using static MovieInfoBackend.Helpers.ProgramConstants;  // for ApiRoutePrefix
using System.Security.Claims;
using MovieInfoBackend.Helpers;
using MovieInfoBackend.ViewModels;

namespace MovieInfoBackend.Endpoints;

public class AuthEndpoint
{
    public static void Map(WebApplication app)
    {
        app.MapPost($"{ApiRoutePrefix}/logout", async (SignInManager<ApplicationUser> signInManager,
            // Not used, but must stay: with a required body parameter this route only takes JSON. A request with any
            // other kind of body, or with none, never gets here (it is a 404, like everything else under /api that has
            // no route: see Program.cs), and a JSON body that is null is a 400 before this code runs. A form on another
            // site can send neither a JSON content type nor a JSON body, so it cannot log the user out (CSRF).
            [FromBody] EmptyBodyRequest _) =>
            {
                await signInManager.SignOutAsync();
                return Results.Ok();
            }
        )
        .WithSummary("Logout")
        .WithDescription("Logs out the current user and deletes their session cookie. This function is user-defined, "
                            + "as it is not included in ASP.NET Core Identity in .NET 10.0, oddly. See https://github.com/dotnet/aspnetcore/issues/52834 for details, and code at "
                            + "https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-api-authorization?view=aspnetcore-10.0&preserve-view=true#log-out ."
                            + "NOTE: A JSON body must be specified for this request to work properly, but all content in it is ignored.");

        // Who is logged in, which the frontend asks before it shows a page that needs a login (a login cookie can't
        // be read by scripts, so the frontend can't tell on its own). Answered from the login cookie alone: nothing
        // is looked up, so the request has no rate limit of its own. Not logged in is a 401, as for every other API.
        app.MapGet($"{ApiRoutePrefix}/session", (ClaimsPrincipal user, HttpContext httpContext) =>
            {
                // The answer is only good for as long as the login is, so it is asked for anew every time
                httpContext.Response.Headers.CacheControl = "no-store";
                return Results.Json(new SessionViewModel(user.FindFirstValue(ClaimTypes.Email) ?? user.Identity?.Name ?? ""));
            }
        )
        .WithSummary("Session")
        .WithDescription("The email address of the user who is logged in. Answers 401 when no one is.")
        .RequireAuthorization(ProgramConstants.LoggedInUsersOnlyPolicyName);
    }
}

public class EmptyBodyRequest
{

}