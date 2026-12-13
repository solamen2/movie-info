using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace MovieInfoBackend.Auth;

// The framework's user manager, which also notifies when a failed login locks an account out
public class LockoutNotifyingUserManager(
    IUserStore<ApplicationUser> store,
    IOptions<IdentityOptions> optionsAccessor,
    IPasswordHasher<ApplicationUser> passwordHasher,
    IEnumerable<IUserValidator<ApplicationUser>> userValidators,
    IEnumerable<IPasswordValidator<ApplicationUser>> passwordValidators,
    ILookupNormalizer keyNormalizer,
    IdentityErrorDescriber errors,
    IServiceProvider services,
    ILogger<UserManager<ApplicationUser>> logger,
    ILockoutNotifier lockoutNotifier)
    : UserManager<ApplicationUser>(store, optionsAccessor, passwordHasher, userValidators, passwordValidators, keyNormalizer, errors, services, logger)
{
    // Called for each failed login. The one that reaches the limit (ProgramConfig.MaxFailedLogins) locks the account;
    // logins while it is locked are turned away before they get here, so this notifies once per lockout.
    public override async Task<IdentityResult> AccessFailedAsync(ApplicationUser user)
    {
        IdentityResult result = await base.AccessFailedAsync(user);

        if (result.Succeeded && await IsLockedOutAsync(user))
        {
            await lockoutNotifier.NotifyLockedOutAsync(user, await GetLockoutEndDateAsync(user));
        }

        return result;
    }
}
