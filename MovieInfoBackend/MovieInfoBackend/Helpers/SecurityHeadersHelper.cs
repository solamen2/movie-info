using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace MovieInfoBackend.Helpers;

// The response headers that tell the browser what a page of this app may do, so that a flaw elsewhere (a script that
// got into a page, a page framed by another site) has less to work with
public static partial class SecurityHeadersHelper
{
    // A <script> element with code of its own in it, as opposed to one that names a file with "src"
    [GeneratedRegex(@"<script(?![^>]*\ssrc\s*=)[^>]*>(.*?)</script>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex InlineScriptRegex { get; }

    // What the browser checks a script written into a page against: the page may only run it if the policy lists
    // this hash of exactly that text
    public static IReadOnlyList<string> GetInlineScriptHashes(string html)
    {
        return [.. InlineScriptRegex.Matches(html)
            .Select(match => match.Groups[1].Value)
            .Where(script => !string.IsNullOrWhiteSpace(script))
            .Select(script => $"'sha256-{Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(script)))}'")
            .Distinct()];
    }

    // The content security policy: where each kind of thing on a page may come from
    public static string GetContentSecurityPolicy(IEnumerable<string> inlineScriptHashes)
    {
        string scriptSources = string.Join(" ", inlineScriptHashes.Prepend("'self'"));

        return string.Join("; ",
            "default-src 'self'",  // anything not listed below: this site only
            $"script-src {scriptSources}",  // the app's own script files, plus the scripts written into index.html
            "style-src 'self' 'unsafe-inline'",  // the app's style sheets, and style attributes on elements
            "img-src 'self' data: https:",  // posters, photos and logos come from several sites (TMDB, IMDb, Wikipedia)
            "font-src 'self'",
            "connect-src 'self'",  // the frontend only ever calls this app's own API
            "manifest-src 'self'",
            "object-src 'none'",  // no plugins
            "base-uri 'self'",
            "form-action 'self'",
            "frame-ancestors 'none'");  // no other site may show this one in a frame
    }

    public static IReadOnlyDictionary<string, string> GetSecurityHeaders(string contentSecurityPolicy)
    {
        return new Dictionary<string, string>
        {
            ["Content-Security-Policy"] = contentSecurityPolicy,
            ["X-Content-Type-Options"] = "nosniff",  // a file is what its content type says, never guessed at
            ["X-Frame-Options"] = "DENY",  // the same as frame-ancestors above, for browsers that predate it
            ["Referrer-Policy"] = "strict-origin-when-cross-origin",  // other sites are told the site a link came from, never the page
            ["Cross-Origin-Opener-Policy"] = "same-origin",  // a page of another site that opens this one gets no handle to it
            ["Permissions-Policy"] = "camera=(), geolocation=(), microphone=(), payment=(), usb=()",  // none of which the app uses
        };
    }
}
