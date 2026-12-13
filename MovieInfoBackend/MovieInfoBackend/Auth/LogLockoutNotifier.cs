using MovieInfoBackend.Helpers;

namespace MovieInfoBackend.Auth;

// Notifies by logging an error, which every environment logs (see the appsettings files). To be told right away,
// alert on the message's text, "ACCOUNT LOCKED OUT", wherever the logs go.
public class LogLockoutNotifier : ILockoutNotifier
{
    public Task NotifyLockedOutAsync(ApplicationUser user, DateTimeOffset? lockoutEnd)
    {
        AppLog.Here().ForContext("Username", user.UserName).ForContext("UserId", user.Id)
            .Error("ACCOUNT LOCKED OUT: too many failed logins for {LockedOutUsername}; locked until {LockoutEnd:u}", user.UserName, lockoutEnd);

        return Task.CompletedTask;
    }
}
