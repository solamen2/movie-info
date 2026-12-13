namespace MovieInfoBackend.Auth;

// How to send the email that tells of a locked-out account: the "LockoutEmail" section of the configuration, which
// each site gets from its secrets (environment variables LockoutEmail__SmtpHost and so on). Without it no email is
// sent; the lockout is still logged.
public class LockoutEmailOptions
{
    public const string SectionName = "LockoutEmail";

    public string? SmtpHost { get; set; }  // e.g. smtp.gmail.com
    public int SmtpPort { get; set; } = 587;  // the port for sending mail with STARTTLS
    public bool UseTls { get; set; } = true;  // only ever false for a test server on the same machine
    public string? SmtpUsername { get; set; }
    public string? SmtpPassword { get; set; }  // for Gmail, an app password, not the account's own
    public string? From { get; set; }  // usually the same address as SmtpUsername
    public string? To { get; set; }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(SmtpHost) && !string.IsNullOrWhiteSpace(From) && !string.IsNullOrWhiteSpace(To);
}
