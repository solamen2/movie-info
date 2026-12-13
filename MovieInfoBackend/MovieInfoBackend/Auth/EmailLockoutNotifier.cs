using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
using MovieInfoBackend.Helpers;

namespace MovieInfoBackend.Auth;

// Notifies of a locked-out account by logging it (see LogLockoutNotifier) and, where email is set up (see
// LockoutEmailOptions), by email as well
public class EmailLockoutNotifier(
    IOptions<LockoutEmailOptions> emailOptions,
    ILockoutEmailSender emailSender,
    IHostEnvironment environment,
    TimeProvider timeProvider) : ILockoutNotifier
{
    private readonly LogLockoutNotifier _logLockoutNotifier = new();
    // When the last email about each account was sent, by user ID
    private readonly ConcurrentDictionary<string, DateTimeOffset> _lastEmailed = new();

    public async Task NotifyLockedOutAsync(ApplicationUser user, DateTimeOffset? lockoutEnd)
    {
        await _logLockoutNotifier.NotifyLockedOutAsync(user, lockoutEnd);

        LockoutEmailOptions options = emailOptions.Value;
        if (!options.IsConfigured)
        {
            return;
        }

        // Someone who keeps an account locked out (it locks again a few minutes after each lockout ends) must not
        // be able to fill a mailbox by it: one email per account per ProgramConfig.MinTimeBetweenLockoutEmails
        DateTimeOffset now = timeProvider.GetUtcNow();
        if (_lastEmailed.TryGetValue(user.Id, out DateTimeOffset lastEmailed) && now - lastEmailed < ProgramConfig.MinTimeBetweenLockoutEmails)
        {
            return;
        }
        _lastEmailed[user.Id] = now;

        try
        {
            string subject = $"[Movie Info {environment.EnvironmentName}] Account locked out: {user.UserName}";
            string body = $"The account {user.UserName} was locked out after {ProgramConfig.MaxFailedLogins} failed logins in a row, "
                + $"on the {environment.EnvironmentName} site.\n\n"
                + $"It is locked until {lockoutEnd:u}. Either its owner forgot the password, or someone is guessing at it.\n\n"
                + $"No more than one of these emails is sent per account every {ProgramConfig.MinTimeBetweenLockoutEmails.TotalMinutes:0} minutes; "
                + "the logs have every lockout (search them for \"ACCOUNT LOCKED OUT\").\n";

            await emailSender.SendAsync(options, subject, body);
        }
        catch (Exception e)
        {
            // The login that caused the lockout must still be answered, and the lockout is in the logs either way
            AppLog.Here().ForContext("Username", user.UserName).Error(e, "Sending the email about a locked-out account failed.");
        }
    }
}
