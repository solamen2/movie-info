using System.Text.RegularExpressions;

namespace MovieInfoBackend.Helpers;

// Tells a well-formed IMDB ID from anything else. An ID from a request is checked here before it is used: it goes
// into cache keys, into the addresses of calls to other sites, and into Wikidata queries as a string literal.
public static partial class ImdbIdHelper
{
    // A movie's, TV series' or episode's ID: "tt" followed by digits
    public static bool IsTitleId(string? imdbId)
    {
        return imdbId != null && TitleIdRegex.IsMatch(imdbId);
    }

    // A person's ID: "nm" followed by digits
    public static bool IsPersonId(string? imdbId)
    {
        return imdbId != null && PersonIdRegex.IsMatch(imdbId);
    }

    [GeneratedRegex(@"^tt\d+\z")]
    private static partial Regex TitleIdRegex { get; }

    [GeneratedRegex(@"^nm\d+\z")]
    private static partial Regex PersonIdRegex { get; }
}
