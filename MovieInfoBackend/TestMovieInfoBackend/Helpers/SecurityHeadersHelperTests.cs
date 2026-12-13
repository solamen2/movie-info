using System.Security.Cryptography;
using System.Text;
using MovieInfoBackend.Helpers;

namespace TestMovieInfoBackend.Helpers;

public class SecurityHeadersHelperTests
{
    private static string HashOf(string script)
    {
        return $"'sha256-{Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(script)))}'";
    }

    [Fact]
    public void GetInlineScriptHashes_PageWithInlineScript_ReturnsHashOfExactlyItsText()
    {
        string script = "\n      try { var theme = localStorage.getItem(\"theme\"); } catch (e) {}\n    ";
        string html = $"<html><head><script>{script}</script></head><body></body></html>";

        IReadOnlyList<string> hashes = SecurityHeadersHelper.GetInlineScriptHashes(html);

        Assert.Equal([HashOf(script)], hashes);
    }

    [Fact]
    public void GetInlineScriptHashes_ScriptsThatNameAFile_AreNotHashed()
    {
        string html = "<html><head><script type=\"module\" crossorigin src=\"/assets/index-abc.js\"></script></head>"
            + "<body><script src='/other.js'></script></body></html>";

        IReadOnlyList<string> hashes = SecurityHeadersHelper.GetInlineScriptHashes(html);

        Assert.Empty(hashes);
    }

    [Fact]
    public void GetInlineScriptHashes_SeveralInlineScripts_ReturnsEachOnceAndSkipsEmptyOnes()
    {
        string html = "<script>a()</script><SCRIPT type=\"text/javascript\">b()</SCRIPT><script>a()</script><script>  </script>";

        IReadOnlyList<string> hashes = SecurityHeadersHelper.GetInlineScriptHashes(html);

        Assert.Equal([HashOf("a()"), HashOf("b()")], hashes);
    }

    [Fact]
    public void GetInlineScriptHashes_PageWithoutScripts_ReturnsNone()
    {
        Assert.Empty(SecurityHeadersHelper.GetInlineScriptHashes("<html><body><p>Hello</p></body></html>"));
    }

    [Fact]
    public void GetContentSecurityPolicy_WithHashes_AllowsOwnScriptsAndTheHashedOnesOnly()
    {
        string policy = SecurityHeadersHelper.GetContentSecurityPolicy(["'sha256-abc='", "'sha256-def='"]);

        Assert.Contains("script-src 'self' 'sha256-abc=' 'sha256-def=';", policy);
        Assert.DoesNotContain("'unsafe-eval'", policy);
        // 'unsafe-inline' is for styles only, never for scripts
        Assert.DoesNotContain("'unsafe-inline'", policy.Split("; ").Single(directive => directive.StartsWith("script-src", StringComparison.Ordinal)));
    }

    [Fact]
    public void GetContentSecurityPolicy_WithoutHashes_AllowsOwnScriptsOnly()
    {
        string policy = SecurityHeadersHelper.GetContentSecurityPolicy([]);

        Assert.Contains("script-src 'self';", policy);
    }

    [Theory]
    [InlineData("default-src 'self'")]
    [InlineData("connect-src 'self'")]
    [InlineData("object-src 'none'")]
    [InlineData("base-uri 'self'")]
    [InlineData("form-action 'self'")]
    [InlineData("frame-ancestors 'none'")]
    public void GetContentSecurityPolicy_Always_HasDirective(string directive)
    {
        string policy = SecurityHeadersHelper.GetContentSecurityPolicy([]);

        Assert.Contains(directive, policy.Split("; "));
    }

    [Fact]
    public void GetSecurityHeaders_Always_HasThePolicyAndTheOtherHeaders()
    {
        IReadOnlyDictionary<string, string> headers = SecurityHeadersHelper.GetSecurityHeaders("default-src 'self'");

        Assert.Equal("default-src 'self'", headers["Content-Security-Policy"]);
        Assert.Equal("nosniff", headers["X-Content-Type-Options"]);
        Assert.Equal("DENY", headers["X-Frame-Options"]);
        Assert.Equal("strict-origin-when-cross-origin", headers["Referrer-Policy"]);
        Assert.Equal("same-origin", headers["Cross-Origin-Opener-Policy"]);
        Assert.Contains("camera=()", headers["Permissions-Policy"]);
    }
}
