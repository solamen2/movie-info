using System.Diagnostics.CodeAnalysis;

namespace MovieInfoBackend.Helpers;

public static class RequestTextHelper
{
    // Text from a request, with any line breaks taken out. None of this app's text parameters (an IMDB ID, a search)
    // can properly contain one, and one that got into a log message would let a caller make a single request look
    // like several log entries ("log forging"). Call this on such a parameter before anything else uses it.
    [return: NotNullIfNotNull(nameof(text))]
    public static string? WithoutLineBreaks(string? text)
    {
        return text?.Replace("\r", "", StringComparison.Ordinal).Replace("\n", "", StringComparison.Ordinal);
    }
}
