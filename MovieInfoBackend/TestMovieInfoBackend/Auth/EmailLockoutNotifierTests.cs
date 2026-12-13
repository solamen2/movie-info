using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Moq;
using MovieInfoBackend.Auth;

namespace TestMovieInfoBackend.Auth;

public class EmailLockoutNotifierTests
{
    // A clock that the test moves along
    private sealed class TestTimeProvider : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow()
        {
            return Now;
        }
    }

    private static readonly LockoutEmailOptions ConfiguredOptions = new()
    {
        SmtpHost = "smtp.example.com",
        From = "app@example.com",
        To = "owner@example.com",
    };

    private static (EmailLockoutNotifier notifier, Mock<ILockoutEmailSender> emailSender, TestTimeProvider timeProvider) GetNotifier(LockoutEmailOptions options)
    {
        Mock<ILockoutEmailSender> emailSender = new();
        Mock<IHostEnvironment> environment = new();
        environment.Setup(e => e.EnvironmentName).Returns("Staging");
        TestTimeProvider timeProvider = new();

        return (new EmailLockoutNotifier(Options.Create(options), emailSender.Object, environment.Object, timeProvider), emailSender, timeProvider);
    }

    private static ApplicationUser GetUser(string id = "user-1")
    {
        return new ApplicationUser { Id = id, UserName = $"{id}@example.com" };
    }

    [Fact]
    public async Task NotifyLockedOutAsync_EmailSetUp_SendsAnEmailNamingTheAccountAndTheSite()
    {
        (EmailLockoutNotifier? notifier, Mock<ILockoutEmailSender>? emailSender, TestTimeProvider _) = GetNotifier(ConfiguredOptions);

        await notifier.NotifyLockedOutAsync(GetUser(), new DateTimeOffset(2026, 12, 11, 12, 5, 0, TimeSpan.Zero));

        emailSender.Verify(s => s.SendAsync(
            ConfiguredOptions,
            It.Is<string>(subject => subject.Contains("user-1@example.com") && subject.Contains("Staging")),
            It.Is<string>(body => body.Contains("user-1@example.com") && body.Contains("2026-12-11 12:05:00Z"))), Times.Once);
    }

    [Theory]
    [InlineData(null, "app@example.com", "owner@example.com")]
    [InlineData("smtp.example.com", null, "owner@example.com")]
    [InlineData("smtp.example.com", "app@example.com", " ")]
    public async Task NotifyLockedOutAsync_EmailNotSetUp_SendsNothing(string? smtpHost, string? from, string? to)
    {
        (EmailLockoutNotifier? notifier, Mock<ILockoutEmailSender>? emailSender, TestTimeProvider _) = GetNotifier(new LockoutEmailOptions { SmtpHost = smtpHost, From = from, To = to });

        await notifier.NotifyLockedOutAsync(GetUser(), null);

        emailSender.Verify(s => s.SendAsync(It.IsAny<LockoutEmailOptions>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task NotifyLockedOutAsync_SameAccountLockedOutAgainSoonAfter_SendsOneEmailUntilTheTimeIsUp()
    {
        (EmailLockoutNotifier? notifier, Mock<ILockoutEmailSender>? emailSender, TestTimeProvider? timeProvider) = GetNotifier(ConfiguredOptions);
        ApplicationUser user = GetUser();

        await notifier.NotifyLockedOutAsync(user, null);
        timeProvider.Now += MovieInfoBackend.ProgramConfig.MinTimeBetweenLockoutEmails - TimeSpan.FromSeconds(1);
        await notifier.NotifyLockedOutAsync(user, null);
        emailSender.Verify(s => s.SendAsync(It.IsAny<LockoutEmailOptions>(), It.IsAny<string>(), It.IsAny<string>()), Times.Once);

        timeProvider.Now += TimeSpan.FromSeconds(1);
        await notifier.NotifyLockedOutAsync(user, null);
        emailSender.Verify(s => s.SendAsync(It.IsAny<LockoutEmailOptions>(), It.IsAny<string>(), It.IsAny<string>()), Times.Exactly(2));
    }

    [Fact]
    public async Task NotifyLockedOutAsync_AnotherAccountLockedOutSoonAfter_SendsAnEmailForEach()
    {
        (EmailLockoutNotifier? notifier, Mock<ILockoutEmailSender>? emailSender, TestTimeProvider _) = GetNotifier(ConfiguredOptions);

        await notifier.NotifyLockedOutAsync(GetUser("user-1"), null);
        await notifier.NotifyLockedOutAsync(GetUser("user-2"), null);

        emailSender.Verify(s => s.SendAsync(It.IsAny<LockoutEmailOptions>(), It.IsAny<string>(), It.IsAny<string>()), Times.Exactly(2));
    }

    [Fact]
    public async Task NotifyLockedOutAsync_SendingFails_DoesNotThrow()
    {
        (EmailLockoutNotifier? notifier, Mock<ILockoutEmailSender>? emailSender, TestTimeProvider _) = GetNotifier(ConfiguredOptions);
        emailSender.Setup(s => s.SendAsync(It.IsAny<LockoutEmailOptions>(), It.IsAny<string>(), It.IsAny<string>()))
            .ThrowsAsync(new InvalidOperationException("The mail server is down"));

        await notifier.NotifyLockedOutAsync(GetUser(), null);  // the login that caused the lockout must still be answered
    }
}
