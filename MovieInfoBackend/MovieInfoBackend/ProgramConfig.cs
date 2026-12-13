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

    // Development-only config
    public static readonly LocalDbConnType DbConnType = LocalDbConnType.AzureDev;  // should always be set to AzureDev in checked-in version
}