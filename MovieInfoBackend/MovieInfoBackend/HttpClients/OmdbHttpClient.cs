using MovieInfoBackend.Helpers;
using System.Text.Json;
using Microsoft.Net.Http.Headers;
using MovieInfoBackend.DataModels;

namespace MovieInfoBackend.HttpClients;

public class OmdbHttpClient
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;

    // What the OMDB answers for an ID it has nothing for
    private static readonly HashSet<string> RoutineErrors = ["Incorrect IMDb ID.", "Error getting data."];

    public OmdbHttpClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
        _apiKey = Environment.GetEnvironmentVariable("OMDB_API_KEY") ?? "No OMDB API Key Found";

        _httpClient.BaseAddress = new Uri("https://www.omdbapi.com");
        _httpClient.DefaultRequestHeaders.Add(HeaderNames.Accept, "application/json");
        _httpClient.DefaultRequestHeaders.Add(HeaderNames.Referer, "https://movieinfo.dev/");
    }

    public async Task<OmdbResponseDataModel?> GetMedia(string imdbId)
    {
        // NOTE: The OMDB seems to sometimes return truncated plot summaries for TV episodes, regardless of the value of the "plot" parameter
        using HttpResponseMessage response = await _httpClient.GetAsync($"?i={Uri.EscapeDataString(imdbId)}&apikey={_apiKey}&plot=full");
        if (response.StatusCode != System.Net.HttpStatusCode.OK)
        {
            return null;
        }

        string responseJsonString = await response.Content.ReadAsStringAsync();

        return GetModelFromResponse(responseJsonString);
    }

    public static OmdbResponseDataModel? GetModelFromResponse(string responseJsonString)
    {
        OmdbErrorResponseDataModel? errorResponseDataModel = JsonSerializer.Deserialize<OmdbErrorResponseDataModel>(responseJsonString);
        if (errorResponseDataModel == null)
        {
            return null;
        }
        if (errorResponseDataModel.Response == "False")
        {
            OmdbErrorResponseWithReasonDataModel? errorResponseWithReasonDataModel = JsonSerializer.Deserialize<OmdbErrorResponseWithReasonDataModel>(responseJsonString);
            // Callers make do without the OMDB's data. It lacks many titles (TV episodes above all), so those errors are
            // routine; any other (a used up request limit, a bad API key) is worth a warning.
            string reason = errorResponseWithReasonDataModel?.Error ?? "<no reason given>";
            if (RoutineErrors.Contains(reason))
            {
                AppLog.Here().Debug($"OMDB has no data: {reason}");
            }
            else
            {
                AppLog.Here().Warning($"OMDB returned an error: {reason}");
            }
            return null;
        }

        return JsonSerializer.Deserialize<OmdbResponseDataModel>(responseJsonString);
    }
}