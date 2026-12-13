namespace MovieInfoBackend.Helpers;

public static class SiteHostNamesHelper
{
    // Whether a request's host name (without its port) is one of the site's own. A site host name is either a whole
    // name ("movieinfo.dev") or, starting with "*.", any subdomain of one ("*.movieinfo.dev" is "www.movieinfo.dev" and
    // "a.b.movieinfo.dev", but not "movieinfo.dev" itself). Upper and lower case are the same.
    public static bool IsSiteHostName(string host, IEnumerable<string> siteHostNames)
    {
        return !string.IsNullOrEmpty(host) && siteHostNames.Any(siteHostName =>
            siteHostName.StartsWith("*.", StringComparison.Ordinal)
                ? host.Length > siteHostName.Length - 1 && host.EndsWith(siteHostName[1..], StringComparison.OrdinalIgnoreCase)
                : host.Equals(siteHostName, StringComparison.OrdinalIgnoreCase));
    }
}
