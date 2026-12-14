using System.Net;
using MovieInfoBackend.Helpers;

namespace MovieInfoBackend.HttpClients;

public static class HttpClientExtensions
{
    // The body of the answer to a GET request, or null when the answer is anything but a 200. Every call the app
    // makes to another site goes through here, which is also where those calls are logged:
    //   - an answer that isn't a 200 as a warning, except a 404 (routine: an ID the site doesn't know), which is debug;
    //   - the body itself only at the verbose level, which no environment logs unless its appsettings file is
    //     changed to (bodies run to thousands of lines each). `logBody` is false for the downloads of whole datasets.
    // Only the host and path are ever logged, never the query string: the OMDB's holds the API key.
    public static async Task<string?> GetStringOrNull(this HttpClient httpClient, string requestUri, bool logBody = true)
    {
        using HttpResponseMessage response = await httpClient.GetAsync(requestUri);

        string source = $"{httpClient.BaseAddress?.Host}/{requestUri.Split('?')[0]}";
        if (response.StatusCode != HttpStatusCode.OK)
        {
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                AppLog.Here().Debug("{Source} answered {StatusCode}", source, (int)response.StatusCode);
            }
            else
            {
                AppLog.Here().Warning("{Source} answered {StatusCode}", source, (int)response.StatusCode);
            }
            return null;
        }

        string body = await response.Content.ReadAsStringAsync();
        if (logBody)
        {
            AppLog.Here().Verbose("{Source} answered:\n{Body}", source, body);
        }

        return body;
    }
}
