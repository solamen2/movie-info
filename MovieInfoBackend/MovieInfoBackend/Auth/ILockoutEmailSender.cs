namespace MovieInfoBackend.Auth;

public interface ILockoutEmailSender
{
    Task SendAsync(LockoutEmailOptions options, string subject, string body);
}
