using System.Text.Json;
using Microsoft.Net.Http.Headers;
using MovieInfoBackend.DataModels;

namespace MovieInfoBackend.HttpClients;

public class WikipediaHttpClient
{
    private readonly HttpClient _httpClient;

    public WikipediaHttpClient(HttpClient httpClient)
    {
        _httpClient = httpClient;

        _httpClient.BaseAddress = new Uri("https://en.wikipedia.org/w/");
        _httpClient.DefaultRequestHeaders.Add(HeaderNames.Accept, "application/json");
        _httpClient.DefaultRequestHeaders.Add(HeaderNames.Referer, "https://movieinfo.dev/");
        // Wikimedia asks API clients to identify themselves: https://foundation.wikimedia.org/wiki/Policy:Wikimedia_Foundation_User-Agent_Policy
        _httpClient.DefaultRequestHeaders.Add(HeaderNames.UserAgent, "movie-info/1.0 (https://movieinfo.dev/)");
    }

    public async Task<string?> GetMovieLink(string title, int? year, CancellationToken cancellationToken = default)
    {
        if (year != null)
        {
            string? link = await GetLink($"{title} ({year} film)", cancellationToken);
            if (link != "")  // Found, or the call failed (null)
            {
                return link;
            }
        }
        return await GetLink(title, cancellationToken);
    }

    public async Task<string?> GetPersonLink(string name, CancellationToken cancellationToken = default)
    {
        return await GetLink(name, cancellationToken);
    }

    public async Task<string?> GetTvSeriesLink(string name, CancellationToken cancellationToken = default)
    {
        return await GetLink($"{name} (TV series)", cancellationToken);
    }

    private async Task<string?> GetLink(string searchQuery, CancellationToken cancellationToken)
    {
        string? responseJsonString = await _httpClient.GetStringOrNull($"api.php?action=opensearch&search={Uri.EscapeDataString(searchQuery)}&limit=1&namespace=0&format=json", cancellationToken);
        if (responseJsonString == null)
        {
            return null;
        }

        WikipediaOpenSearchResponseDataModel? openSearchResponseDataModel = GetModelFromResponse(responseJsonString);
        return openSearchResponseDataModel?.Links switch
        {
            null => null,
            [string firstLink, ..] => firstLink,
            [] => "",
        };
    }

    // The whole text of the English Wikipedia page with the given title, as plain text: no markup, references or tables,
    // and its section headings written as in wikitext ("== Plot =="). Redirects are followed.
    // "" when there is no such page, null when the call failed.
    public async Task<string?> GetPageText(string title, CancellationToken cancellationToken = default)
    {
        string? responseJsonString = await _httpClient.GetStringOrNull($"api.php?action=query&prop=extracts&explaintext=1&exsectionformat=wiki&redirects=1&titles={Uri.EscapeDataString(title)}&format=json&formatversion=2", cancellationToken);
        if (responseJsonString == null)
        {
            return null;
        }

        WikipediaExtractResponseDataModel? extractResponseDataModel = GetExtractModelFromResponse(responseJsonString);
        return extractResponseDataModel?.Query?.Pages is [WikipediaExtractPageDataModel page, ..]
            ? page.Missing ? "" : page.Extract
            : null;
    }

    public static WikipediaExtractResponseDataModel? GetExtractModelFromResponse(string responseJsonString)
    {
        return JsonSerializer.Deserialize<WikipediaExtractResponseDataModel>(responseJsonString);
    }

    public static WikipediaOpenSearchResponseDataModel? GetModelFromResponse(string responseJsonString)
    {
        // See WikipediaOpenSearchResponseDataModel for the shape of the response
        JsonElement[]? responseElements = JsonSerializer.Deserialize<JsonElement[]>(responseJsonString);
        return responseElements == null || responseElements.Length < 4
            ? null
            : new WikipediaOpenSearchResponseDataModel
            {
                SearchQuery = responseElements[0].GetString() ?? "",
                Titles = responseElements[1].Deserialize<string[]>() ?? [],
                Descriptions = responseElements[2].Deserialize<string[]>() ?? [],
                Links = responseElements[3].Deserialize<string[]>() ?? [],
            };
    }
}
