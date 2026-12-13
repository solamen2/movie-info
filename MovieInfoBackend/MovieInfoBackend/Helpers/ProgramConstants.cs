namespace MovieInfoBackend.Helpers;

public static class ProgramConstants
{
    public static string LoggedInUsersOnlyPolicyName => "LoggedInUsersOnlyPolicy";
    public static string LoggedInUsersOnlyPolicyClaimName => "EmailAddressClaim";
    public static string SearchUsersOnlyPolicyName => "SearchUsersOnlyPolicy";
    public static string SearchUsersOnlyPolicyClaimName => "IsSearchUserClaim";
    public static string ApiRoutePrefix => "/api";
    public static string HealthCheckRoute => "/healthz";  // also the health check path in fly.toml
    public static string TokenRateLimiterPolicyName => "TokenRateLimiterPolicy";
    public static string IdentityRateLimiterPolicyName => "IdentityRateLimiterPolicy";
    // The routes of the framework's identity API (MapIdentityApi) that are in use; see where they are mapped. (Logging
    // out is the app's own route: see AuthEndpoint.)
    public static string RegisterRoute => $"{ApiRoutePrefix}/register";
    public static IReadOnlyList<string> IdentityRoutesInUse => [$"{ApiRoutePrefix}/login", RegisterRoute];
    // The environment (ASPNETCORE_ENVIRONMENT) of the dev site on Fly.io, and of nothing else (see fly.toml and appsettings.Dev.json). But not
    // "Development", which is for a developer's own machine: that one shows the details of errors to whoever causes them.
    public static string DevSiteEnvironmentName => "Dev";
}