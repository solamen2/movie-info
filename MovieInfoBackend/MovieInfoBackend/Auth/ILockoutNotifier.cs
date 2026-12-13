namespace MovieInfoBackend.Auth;

// Tells the people running the app that an account was locked out for too many failed logins: either someone
// forgot their password, or someone is guessing at it
public interface ILockoutNotifier
{
    Task NotifyLockedOutAsync(ApplicationUser user, DateTimeOffset? lockoutEnd);
}
