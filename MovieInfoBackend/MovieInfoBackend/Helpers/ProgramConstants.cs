namespace MovieInfoBackend.Helpers;

public static class ProgramConstants
{
    public const string LoggedInUsersOnlyPolicyName = "LoggedInUsersOnlyPolicy";
    public const string LoggedInUsersOnlyPolicyClaimName = "EmailAddressClaim";
    public const string SearchUsersOnlyPolicyName = "SearchUsersOnlyPolicy";
    public const string SearchUsersOnlyPolicyClaimName = "IsSearchUserClaim";
    public const string ApiRoutePrefix = "/api";
    public const string HealthCheckRoute = "/healthz";  // also the health check path in fly.toml
    public const string TokenRateLimiterPolicyName = "TokenRateLimiterPolicy";
    public const string IdentityRateLimiterPolicyName = "IdentityRateLimiterPolicy";
    // The routes of the framework's identity API (MapIdentityApi) that are in use; see where they are mapped. (Logging
    // out is the app's own route: see AuthEndpoint.)
    public const string RegisterRoute = $"{ApiRoutePrefix}/register";
    public const string LoginRoute = $"{ApiRoutePrefix}/login";
    public static IReadOnlyList<string> IdentityRoutesInUse => [LoginRoute, RegisterRoute];
    // The environment (ASPNETCORE_ENVIRONMENT) of the dev site on Fly.io, and of nothing else (see fly.toml and appsettings.Dev.json). But not
    // "Development", which is for a developer's own machine: that one shows the details of errors to whoever causes them.
    public const string DevSiteEnvironmentName = "Dev";
}