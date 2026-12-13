using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using MovieInfoBackend.Auth;

namespace TestMovieInfoBackend.Auth;

public class LockoutNotifyingUserManagerTests
{
    private const int MaxFailedLogins = 3;

    // A user store that keeps the one user's failed logins and lockout in memory, the way the database would
    private static (LockoutNotifyingUserManager userManager, Mock<ILockoutNotifier> lockoutNotifier) GetUserManager(ApplicationUser user)
    {
        Mock<IUserStore<ApplicationUser>> store = new();
        Mock<IUserLockoutStore<ApplicationUser>> lockoutStore = store.As<IUserLockoutStore<ApplicationUser>>();
        lockoutStore.Setup(s => s.UpdateAsync(user, It.IsAny<CancellationToken>())).ReturnsAsync(IdentityResult.Success);
        lockoutStore.Setup(s => s.IncrementAccessFailedCountAsync(user, It.IsAny<CancellationToken>())).ReturnsAsync(() => ++user.AccessFailedCount);
        lockoutStore.Setup(s => s.ResetAccessFailedCountAsync(user, It.IsAny<CancellationToken>())).Callback(() => user.AccessFailedCount = 0).Returns(Task.CompletedTask);
        lockoutStore.Setup(s => s.GetLockoutEnabledAsync(user, It.IsAny<CancellationToken>())).ReturnsAsync(() => user.LockoutEnabled);
        lockoutStore.Setup(s => s.GetLockoutEndDateAsync(user, It.IsAny<CancellationToken>())).ReturnsAsync(() => user.LockoutEnd);
        lockoutStore.Setup(s => s.SetLockoutEndDateAsync(user, It.IsAny<DateTimeOffset?>(), It.IsAny<CancellationToken>()))
            .Callback((ApplicationUser _, DateTimeOffset? lockoutEnd, CancellationToken _) => user.LockoutEnd = lockoutEnd).Returns(Task.CompletedTask);

        IdentityOptions identityOptions = new();
        identityOptions.Lockout.MaxFailedAccessAttempts = MaxFailedLogins;

        Mock<ILockoutNotifier> lockoutNotifier = new();
        LockoutNotifyingUserManager userManager = new(
            store.Object,
            Options.Create(identityOptions),
            new PasswordHasher<ApplicationUser>(),
            [],
            [],
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            new Mock<IServiceProvider>().Object,
            NullLogger<UserManager<ApplicationUser>>.Instance,
            lockoutNotifier.Object);

        return (userManager, lockoutNotifier);
    }

    [Fact]
    public async Task AccessFailedAsync_FailedLoginsBelowTheLimit_DoesNotNotify()
    {
        ApplicationUser user = new() { UserName = "someone@example.com", LockoutEnabled = true };
        (LockoutNotifyingUserManager? userManager, Mock<ILockoutNotifier>? lockoutNotifier) = GetUserManager(user);

        for (int i = 0; i < MaxFailedLogins - 1; i++)
        {
            Assert.True((await userManager.AccessFailedAsync(user)).Succeeded);
        }

        Assert.False(await userManager.IsLockedOutAsync(user));
        lockoutNotifier.Verify(n => n.NotifyLockedOutAsync(It.IsAny<ApplicationUser>(), It.IsAny<DateTimeOffset?>()), Times.Never);
    }

    [Fact]
    public async Task AccessFailedAsync_FailedLoginThatReachesTheLimit_LocksTheAccountAndNotifiesOnce()
    {
        ApplicationUser user = new() { UserName = "someone@example.com", LockoutEnabled = true };
        (LockoutNotifyingUserManager? userManager, Mock<ILockoutNotifier>? lockoutNotifier) = GetUserManager(user);

        for (int i = 0; i < MaxFailedLogins; i++)
        {
            Assert.True((await userManager.AccessFailedAsync(user)).Succeeded);
        }

        Assert.True(await userManager.IsLockedOutAsync(user));
        lockoutNotifier.Verify(n => n.NotifyLockedOutAsync(user, user.LockoutEnd), Times.Once);
    }

    [Fact]
    public async Task AccessFailedAsync_AccountThatCannotBeLockedOut_DoesNotNotify()
    {
        ApplicationUser user = new() { UserName = "someone@example.com", LockoutEnabled = false };
        (LockoutNotifyingUserManager? userManager, Mock<ILockoutNotifier>? lockoutNotifier) = GetUserManager(user);

        for (int i = 0; i < MaxFailedLogins; i++)
        {
            Assert.True((await userManager.AccessFailedAsync(user)).Succeeded);
        }

        Assert.False(await userManager.IsLockedOutAsync(user));
        lockoutNotifier.Verify(n => n.NotifyLockedOutAsync(It.IsAny<ApplicationUser>(), It.IsAny<DateTimeOffset?>()), Times.Never);
    }
}
