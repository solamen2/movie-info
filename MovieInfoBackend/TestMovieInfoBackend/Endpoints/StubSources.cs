using System.Collections.Concurrent;
using System.Net;

namespace TestMovieInfoBackend.Endpoints;

// Stands in for every site the app gets its data from (see TestApp): each call the app makes to one of them ends up
// here, and is answered from the responses saved in the TestData folder, unless a test has said otherwise for that
// site with Answer() or Throw(). The saved responses are about one movie, one person and one TV series, whose IDs
// are the constants below.
public sealed class StubSources : HttpMessageHandler
{
    // The sites, by host name
    public const string Imdb = "v3.sg.media-imdb.com";
    public const string Tmdb = "api.themoviedb.org";
    public const string Omdb = "www.omdbapi.com";
    public const string Wikidata = "query.wikidata.org";
    public const string Wikipedia = "en.wikipedia.org";
    public const string Oscars = "raw.githubusercontent.com";
    public const string Inflation = "data.bls.gov";

    public const string MovieImdbId = "tt0000001";
    public const int MovieTmdbId = 278;
    public const string PersonImdbId = "nm9000000";
    public const int PersonTmdbId = 11863;
    public const string TvSeriesImdbId = "tt10000002";
    public const int TvSeriesTmdbId = 95;
    public const int SeasonNumber = 6;
    public const int EpisodeNumber = 7;
    public const string EpisodeImdbId = "tt0533466";

    private readonly ConcurrentDictionary<string, Func<CancellationToken, Task<HttpResponseMessage>>> _answersByHost = new();
    private readonly ConcurrentQueue<Uri> _requests = new();

    // Every call the app has made, in order
    public IReadOnlyCollection<Uri> Requests => _requests;

    public IEnumerable<Uri> RequestsTo(string host)
    {
        return _requests.Where(uri => uri.Host == host);
    }

    // From now on, every call to the site gets this answer
    public void Answer(string host, HttpStatusCode statusCode, string content = "")
    {
        _answersByHost[host] = _ => Task.FromResult(new HttpResponseMessage(statusCode) { Content = new StringContent(content) });
    }

    // From now on, every call to the site fails with this exception (a timeout, say)
    public void Throw(string host, Exception exception)
    {
        _answersByHost[host] = _ => Task.FromException<HttpResponseMessage>(exception);
    }

    // From now on, a call to the site gets no answer for as long as the app waits for one. The first task returned is
    // done when the app has made such a call, the second when the app has given up on it.
    public (Task Called, Task GivenUp) Hang(string host)
    {
        TaskCompletionSource called = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource givenUp = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _answersByHost[host] = async cancellationToken =>
        {
            called.TrySetResult();
            try
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }
            finally
            {
                givenUp.TrySetResult();
            }

            throw new InvalidOperationException("An endless wait has ended.");
        };

        return (called.Task, givenUp.Task);
    }

    // From now on, the site answers from the saved responses again
    public void Restore(string host)
    {
        _answersByHost.TryRemove(host, out _);
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Uri uri = request.RequestUri ?? throw new ArgumentException("A request without an address.");
        _requests.Enqueue(uri);

        return _answersByHost.TryGetValue(uri.Host, out Func<CancellationToken, Task<HttpResponseMessage>>? answer)
            ? answer(cancellationToken)
            : Task.FromResult(SavedAnswer(uri));
    }

    private static HttpResponseMessage SavedAnswer(Uri uri)
    {
        string? content = uri.Host switch
        {
            Imdb => TestFiles.Read("SuggestionHttpClientResponse1.json"),
            Tmdb => SavedTmdbAnswer(uri.AbsolutePath),
            Omdb => uri.Query switch
            {
                string query when query.Contains($"i={MovieImdbId}&") => TestFiles.Read("OmdbHttpClientMovieResponse.json"),
                string query when query.Contains($"i={TvSeriesImdbId}&") => TestFiles.Read("OmdbHttpClientTvSeriesResponse.json"),
                string query when query.Contains($"i={EpisodeImdbId}&") => TestFiles.Read("OmdbHttpClientTvEpisodeResponse.json"),
                _ => TestFiles.Read("OmdbHttpClientErrorResponse.json"),
            },
            // The aspect ratios are Wikidata's property P2061; its other query is for the link to the Wikipedia page
            Wikidata => TestFiles.Read(uri.Query.Contains("P2061") ? "WikidataHttpClientMovieResponse.json" : "WikidataHttpClientWikipediaLinkResponse.json"),
            Wikipedia => TestFiles.Read(uri.Query.Contains("action=opensearch") ? "WikipediaHttpClientMovieResponse.json" : "WikipediaHttpClientMovieExtractResponse.json"),
            Oscars => TestFiles.Read("OscarsHttpClientResponse.tsv"),
            Inflation => TestFiles.Read(uri.AbsolutePath.Contains(InflationHttpClient.SeasonallyAdjustedSeriesId)
                ? "InflationHttpClientSeasonallyAdjustedResponse.html"
                : "InflationHttpClientNotSeasonallyAdjustedResponse.html"),
            _ => throw new ArgumentException($"The app called a site the tests have no answers for: {uri.Host}"),
        };

        return content == null
            ? new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("Not Found") }
            : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(content) };
    }

    // Null (a 404) for any ID but the ones above. The saved external IDs are of other titles than the saved
    // suggestions, so the IMDB IDs in them are replaced by the ones above.
    private static string? SavedTmdbAnswer(string path)
    {
        return path switch
        {
            "/3/configuration/countries" => TestFiles.Read("TmdbHttpClientConfigurationCountriesResponse.json"),
            "/3/configuration/languages" => TestFiles.Read("TmdbHttpClientConfigurationLanguagesResponse.json"),
            $"/3/find/{MovieImdbId}" => TestFiles.Read("TmdbHttpClientMovieIdResponse.json"),
            $"/3/find/{PersonImdbId}" => TestFiles.Read("TmdbHttpClientPersonIdResponse.json"),
            $"/3/find/{TvSeriesImdbId}" => TestFiles.Read("TmdbHttpClientTvSeriesIdResponse.json"),
            string find when find.StartsWith("/3/find/", StringComparison.Ordinal) => TestFiles.Read("TmdbHttpClientFindByImdbIdErrorResponse.json"),
            "/3/movie/278" => TestFiles.ReadWithAppended("TmdbHttpClientMovieResponse.json",
                ("credits", "TmdbHttpClientMovieCreditsResponse.json"), ("watch/providers", "TmdbHttpClientMovieWatchProvidersResponse.json")),
            "/3/movie/278/external_ids" => TestFiles.Read("TmdbHttpClientMovieExternalIdsResponse.json").Replace("tt0111161", MovieImdbId),
            "/3/person/11863" => TestFiles.ReadWithAppended("TmdbHttpClientPersonResponse.json",
                ("movie_credits", "TmdbHttpClientPersonMovieCreditsResponse.json"), ("tv_credits", "TmdbHttpClientPersonTvSeriesCreditsResponse.json"),
                ("images", "TmdbHttpClientPersonImagesResponse.json")),
            "/3/person/11863/external_ids" => TestFiles.Read("TmdbHttpClientPersonExternalIdsResponse.json"),
            "/3/tv/95" => TestFiles.ReadWithAppended("TmdbHttpClientTvSeriesResponse.json",
                ("aggregate_credits", "TmdbHttpClientTvSeriesAggregateCreditsResponse.json"), ("watch/providers", "TmdbHttpClientTvSeriesWatchProvidersResponse.json")),
            "/3/tv/95/external_ids" => TestFiles.Read("TmdbHttpClientTvSeriesExternalIdsResponse.json").Replace("tt0118276", TvSeriesImdbId),
            "/3/tv/95/season/6" => TestFiles.ReadWithAppended("TmdbHttpClientTvSeasonResponse.json",
                ("watch/providers", "TmdbHttpClientTvSeasonWatchProvidersResponse.json")),
            "/3/tv/95/season/6/episode/7" => TestFiles.ReadWithAppended("TmdbHttpClientTvEpisodeResponse.json",
                ("credits", "TmdbHttpClientTvEpisodeCreditsResponse.json"), ("external_ids", "TmdbHttpClientTvEpisodeExternalIdsResponse.json")),
            _ => null,
        };
    }
}
