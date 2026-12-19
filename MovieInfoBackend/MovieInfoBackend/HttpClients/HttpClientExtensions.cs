using System.Net;
using MovieInfoBackend.Helpers;

namespace MovieInfoBackend.HttpClients;

public static class HttpClientExtensions
{
    // The body of the answer to a GET request, or null when the answer is a 404: the site doesn't know what was asked
    // for. Any other answer that isn't a 200 (a refused API key, too many requests, an error on the site's side) is
    // the site failing rather than not knowing, and is thrown as an HttpRequestException, as a call that got no answer
    // at all is: callers then can't take a site that is down for an item that doesn't exist (see EndpointHelper's
    // IsSourceFailure for what they do with it). Every call the app makes to another site goes through here, which is
    // also where those calls are logged:
    //   - an answer that isn't a 200 as a warning, except a 404 (routine: an ID the site doesn't know), which is debug;
    //   - the body itself only at the verbose level, which no environment logs unless its appsettings file is
    //     changed to (bodies run to thousands of lines each). `logBody` is false for the downloads of whole datasets.
    // Only the host and path are ever logged, never the query string: the OMDB's holds the API key.
    public static async Task<string?> GetStringOrNull(this HttpClient httpClient, string requestUri, CancellationToken cancellationToken, bool logBody = true)
    {
        using HttpResponseMessage response = await httpClient.GetAsync(requestUri, cancellationToken);

        // The path can hold what a request asked for (an ID, a search), hence OnOneLine
        string source = AppLog.OnOneLine($"{httpClient.BaseAddress?.Host}/{requestUri.Split('?')[0]}")!;
        if (response.StatusCode != HttpStatusCode.OK)
        {
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                AppLog.Here().Debug("{Source} answered {StatusCode}", source, (int)response.StatusCode);
                return null;
            }

            AppLog.Here().Warning("{Source} answered {StatusCode}", source, (int)response.StatusCode);
            throw new HttpRequestException($"{source} answered {(int)response.StatusCode}.", null, response.StatusCode);
        }

        string body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (logBody)
        {
            AppLog.Here().Verbose("{Source} answered:\n{Body}", source, body);
        }

        return body;
    }
}
