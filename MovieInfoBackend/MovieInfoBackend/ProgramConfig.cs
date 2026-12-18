using System.Diagnostics.CodeAnalysis;

namespace MovieInfoBackend;

[ExcludeFromCodeCoverage]
public class ProgramConfig
{
    public static readonly TimeSpan LoginCookieTimeout = TimeSpan.FromDays(7);
    public static readonly int MaxFailedLogins = 50;  // in a row, before the account is locked for a while
    public static readonly TimeSpan MinTimeBetweenLockoutEmails = TimeSpan.FromHours(1);  // per account
    public static readonly int IdentityRequestsPerMinutePerAddress = 20;  // logins and registrations from one IP address
    public static readonly int RegistrationsPerHourPerAddress = 10;  // attempts, whether or not an account results
    public static readonly int MaxCachedItems = 2000;  // movies, people, searches etc. kept in memory at once
    public static readonly TimeSpan DatabaseConnectionIdleTime = TimeSpan.FromSeconds(30);  // how long an unused database connection is kept open at most (see IdleDatabaseConnectionCloser)
    // How long a browser may keep an answer from the API without asking again (see EndpointHelper.CachedByBrowser)
    public static readonly TimeSpan BrowserCacheTimeForDetails = TimeSpan.FromHours(1);  // a movie, person, TV series, season or episode
    public static readonly TimeSpan BrowserCacheTimeForLists = TimeSpan.FromDays(1);  // the Oscars, the inflation data, and the aspect ratios

    // Development-only config
    public static readonly LocalDbConnType DbConnType = LocalDbConnType.AzureDev;  // should always be set to AzureDev in checked-in version
}