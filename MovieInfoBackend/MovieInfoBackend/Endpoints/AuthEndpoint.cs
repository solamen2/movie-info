using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MovieInfoBackend.Auth;
using static MovieInfoBackend.Helpers.ProgramConstants;  // for ApiRoutePrefix
using System.Diagnostics.CodeAnalysis;

namespace MovieInfoBackend.Endpoints;

[ExcludeFromCodeCoverage]
public class AuthEndpoint
{
    public static void Map(WebApplication app)
    {
        app.MapPost($"{ApiRoutePrefix}/logout", async (SignInManager<ApplicationUser> signInManager,
            // Not used, but must stay: a required body parameter makes ASP.NET Core answer 415 to anything that is
            // not JSON and 400 to a missing or null body before this code runs. A form on another site can send
            // neither a JSON content type nor a JSON body, so it cannot log the user out (CSRF).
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
    }
}

public class EmptyBodyRequest
{

}