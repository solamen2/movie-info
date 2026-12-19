using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using MovieInfoBackend.DataModels;
using MovieInfoBackend.Helpers;
using static MovieInfoBackend.Helpers.ProgramConstants;  // for ApiRoutePrefix
using MovieInfoBackend.ViewModels;
using static MovieInfoBackend.DataModels.TmdbConfigurationCountriesResponseDataModel;
using static MovieInfoBackend.DataModels.TmdbConfigurationLanguagesResponseDataModel;

namespace MovieInfoBackend.Endpoints;

public class MovieEndpoint
{
    public const string CachePrefix = "movie-";

    public static void Map(WebApplication app)
    {
        app.MapGet($"{ApiRoutePrefix}/movie", [Authorize]
        async (
                string? imdbId,
                int? tmdbId,
                [FromServices] SuggestionHttpClient suggestionHttpClient,
                [FromServices] OmdbHttpClient omdbHttpClient,
                [FromServices] TmdbHttpClient tmdbHttpClient,
                [FromServices] WikipediaHttpClient wikipediaHttpClient,
                [FromServices] WikidataHttpClient wikidataHttpClient,
                [FromServices] OscarsHttpClient oscarsHttpClient,
                [FromServices] IMemoryCache cache,
                CancellationToken cancellationToken) =>  // cancelled when the caller goes away, which ends the lookups
            {
                if (imdbId == null)
                {
                    imdbId = await EndpointHelper.GetImdbId(tmdbId, CachePrefix, cache, async id => (await tmdbHttpClient.GetMovieExternalIds(id, cancellationToken))?.ImdbId);
                    if (imdbId == null)
                    {
                        return EndpointHelper.NoImdbId("Movie", tmdbId);
                    }
                }
                else if (!ImdbIdHelper.IsTitleId(imdbId))
                {
                    return EndpointHelper.InvalidImdbId("tt");
                }
                else
                {
                    // The IMDB ID says which movie it is. A TMDB ID sent along with it is not used: it could be
                    // another movie's, whose TMDB details would then be cached, for everyone, as this movie's.
                    tmdbId = null;
                }

                string movieCacheKey = CachePrefix + imdbId;
                if (cache.TryGetValue(movieCacheKey, out IResult? cachedMovie) && cachedMovie != null)
                {
                    return cachedMovie;
                }

                // Everything is asked for at once, as far as that goes: some lookups need the answer to another first
                Task<SuggestionViewModel?> suggestionTask = SuggestionEndpoint.GetSuggestionViewModel(imdbId, suggestionHttpClient, cache, cancellationToken);
                Task<OmdbResponseDataModel?> omdbTask = GetOmdbData(imdbId, omdbHttpClient, cancellationToken);
                Task<ConfigurationCountriesLookup?> countriesTask = tmdbHttpClient.GetCountries(cancellationToken);
                Task<ConfigurationLanguagesLookup?> languagesTask = tmdbHttpClient.GetLanguages(cancellationToken);
                Task<OscarsViewModel?> oscarsTask = OscarsEndpoint.GetOscarsViewModel(oscarsHttpClient, cancellationToken);
                Task<List<AspectRatioViewModel>?> aspectRatiosTask = GetAspectRatios(imdbId, wikidataHttpClient, cancellationToken);
                // Wikidata knows the movie's Wikipedia page by its IMDB ID, which is exact (a search by title can land on another film, or on the book)
                Task<string?> wikidataWikipediaLinkTask = GetWikidataWikipediaLink(imdbId, wikidataHttpClient, cancellationToken);
                if ((tmdbId ?? (await tmdbHttpClient.GetFindByImdbIdResults(imdbId, cancellationToken))?.MovieResults?.FirstOrDefault()?.TmdbId) is not int tmdbMovieId)
                {
                    return Results.NotFound($"Movie for search '{imdbId}' was not found in the TMDB.");
                }
                // One call: the credits and the watch providers come with the movie (see TmdbHttpClient.GetMovie)
                Task<TmdbMovieResponseDataModel?> tmdbMovieTask = tmdbHttpClient.GetMovie(tmdbMovieId, cancellationToken);
                // Without a page from Wikidata, Wikipedia is searched by the title and year from the suggestion (see WikipediaHttpClient.GetMovieLink), so that lookup can only start once the suggestion is in
                SuggestionViewModel? suggestion = await suggestionTask;
                Task<string?> wikipediaLinkTask = GetWikipediaLink(wikidataWikipediaLinkTask,
                    suggestion == null ? null : () => wikipediaHttpClient.GetMovieLink(suggestion.Name, suggestion.Year, cancellationToken), cancellationToken);
                // The page's text (for its plot and Rotten Tomatoes critics consensus) is only read from the page Wikidata names: a page found by title is good enough to link to, but not certain enough to quote
                Task<string?> wikipediaPageTextTask = GetWikipediaPageText(wikidataWikipediaLinkTask, wikipediaHttpClient, cancellationToken);

                await Task.WhenAll(omdbTask, countriesTask, languagesTask, oscarsTask, aspectRatiosTask, tmdbMovieTask, wikipediaLinkTask, wikipediaPageTextTask);

                TmdbMovieResponseDataModel? tmdbMovie = await tmdbMovieTask;
                TmdbMovieCreditsResponseDataModel? tmdbCredits = tmdbMovie?.Credits;
                TmdbWatchProvidersResponseDataModel? tmdbWatchProviders = tmdbMovie?.WatchProviders;
                ConfigurationCountriesLookup? countries = await countriesTask;
                ConfigurationLanguagesLookup? languages = await languagesTask;
                if (suggestion == null || tmdbMovie == null || tmdbCredits == null || tmdbWatchProviders == null || countries == null || languages == null)
                {
                    return EndpointHelper.SourceDataUnavailable("movie", "IMDB or the TMDB", imdbId,
                        (suggestion, "IMDB suggestion"), (tmdbMovie, "TMDB details"), (tmdbCredits, "TMDB credits"),
                        (tmdbWatchProviders, "TMDB watch providers"), (countries, "TMDB countries"), (languages, "TMDB languages"));
                }

                // The rest are extras, which the page does without when they are null: that is how each of them says that its lookup failed
                OmdbResponseDataModel? omdb = await omdbTask;
                OscarsViewModel? oscars = await oscarsTask;
                string? wikipediaLink = await wikipediaLinkTask;
                string? wikipediaPageText = await wikipediaPageTextTask;
                List<AspectRatioViewModel>? aspectRatios = await aspectRatiosTask;

                return cache.CacheJson(movieCacheKey, new MovieViewModel(suggestion,
                                                                         omdb ?? OmdbResponseDataModel.GetEmptyOmdbResponseDataModel(),
                                                                         tmdbMovie,
                                                                         tmdbCredits,
                                                                         tmdbWatchProviders,
                                                                         countries,
                                                                         languages,
                                                                         wikipediaLink,
                                                                         WikipediaMovieHelper.GetPlot(wikipediaPageText),
                                                                         WikipediaMovieHelper.GetRtCriticsConsensus(wikipediaPageText),
                                                                         // Null only when the Oscars data is unavailable; a movie without awards gets an empty list
                                                                         oscars == null ? null : OscarAwardsHelper.ForMovie(oscars, suggestion.ItemID, suggestion.Name),
                                                                         aspectRatios),
                                       isComplete: omdb != null && oscars != null && wikipediaLink != null && wikipediaPageText != null && aspectRatios != null);
            }
        )
        .WithSummary("Movie")
        .WithDescription("Searches IMDB, TMDB, OMDB, Wikipedia, Wikidata, and the Academy Awards for detailed information on movies, looked up by IMDB ID or by TMDB ID.")
        .RequireAuthorization(ProgramConstants.LoggedInUsersOnlyPolicyName)
        .RequireAuthorization(ProgramConstants.SearchUsersOnlyPolicyName)
        .RequireRateLimiting(ProgramConstants.TokenRateLimiterPolicyName)
        .SourceFailuresAsBadGateway("movie")
        .CachedByBrowser(ProgramConfig.BrowserCacheTimeForDetails);
    }

    // The OMDB's data for the title with the given IMDB ID (a movie, TV series or episode): empty when the OMDB has
    // none, null when the lookup failed. It is an extra (the OMDB lacks many titles as it is), so a failed lookup is
    // never an error for the page as a whole. (Also used for TV series and episodes.)
    public static Task<OmdbResponseDataModel?> GetOmdbData(string imdbId, OmdbHttpClient omdbHttpClient, CancellationToken cancellationToken)
    {
        return EndpointHelper.OrNullOnFailure(
            async () => await omdbHttpClient.GetMedia(imdbId, cancellationToken) ?? OmdbResponseDataModel.GetEmptyOmdbResponseDataModel(),
            $"Looking up the OMDB data for '{imdbId}'", cancellationToken);
    }

    // The title's aspect ratios from Wikidata: empty when it lists none, null when the lookup failed. They are an extra,
    // so a failed lookup is never an error for the page as a whole. (Also used for TV series.)
    public static async Task<List<AspectRatioViewModel>?> GetAspectRatios(string imdbId, WikidataHttpClient wikidataHttpClient, CancellationToken cancellationToken)
    {
        WikidataSparqlResponseDataModel? wikidataResponseDataModel = await EndpointHelper.OrNullOnFailure(
            () => wikidataHttpClient.GetAspectRatios(imdbId, cancellationToken), $"Looking up the Wikidata aspect ratios for '{imdbId}'", cancellationToken);

        return wikidataResponseDataModel == null ? null : AspectRatiosHelper.FromWikidata(wikidataResponseDataModel);
    }

    // The link to the English Wikipedia page of a movie, TV series or person according to Wikidata: "" when Wikidata knows
    // of none, null when the lookup failed. An extra, so a failed lookup is never an error for the page as a whole.
    public static Task<string?> GetWikidataWikipediaLink(string imdbId, WikidataHttpClient wikidataHttpClient, CancellationToken cancellationToken)
    {
        return EndpointHelper.OrNullOnFailure(
            () => wikidataHttpClient.GetEnglishWikipediaLink(imdbId, cancellationToken), $"Looking up the Wikidata link to the Wikipedia page for '{imdbId}'", cancellationToken);
    }

    // Returns the Wikipedia page link of a movie, TV series or person, "" when Wikipedia has no page for it, or null when the lookup failed (or had nothing to search for).
    // The page Wikidata names for it when there is one; otherwise (Wikidata knows of none, or could not be asked) the page that `search` finds: a search of Wikipedia by
    // title or name, which is null when there is no title or name to search for.
    //
    // NOTE ON THE FALLBACK (the search by title, WikipediaHttpClient.GetMovieLink): it is only good enough to link to, which is why the plot and the Rotten Tomatoes
    // critics consensus are never read from the page it finds (see GetWikipediaPageText). It is rarely needed: Wikidata names no page when it is down, when the movie
    // has no English Wikipedia page (the usual reason), or when its Wikidata item lacks the IMDB ID (about 2.7% of some 2,000 film pages checked in November 2026).
    // But when it is needed it is often wrong. Tried then on 1,858 films with a page and 195 without one (searching by their Wikidata titles and years), it:
    //   - linked the wrong page for 19% of the films that have one: another film of a similar name ("Amélie" finds "Amelia (2009 film)"), the book a film is based
    //     on ("Battlefield Earth"), or what a film is named after ("Deepwater Horizon");
    //   - linked some page for 54% of the films that have none.
    //
    // A better fallback was built and then taken out again, as a lot of code and tests for a rare case. Should it be wanted after all, this is what it did, and on the
    // same films it found the right page for 99.5% of those that have one (wrong for 0.2%, none for 0.4%) and linked a page for 4% of those that have none:
    //   1. Ask Wikipedia which articles link to the movie's IMDB page: action=query&list=exturlusage&euquery=www.imdb.com/title/<IMDB ID>&eunamespace=0&euprop=title|url
    //      (it matches by the start of the address, so drop links whose ID only starts with this one). On its own this found 96% of the pages, with one mistake.
    //   2. Get what is needed to judge those pages, all in one call: action=query&titles=<A|B|C>&redirects=1&prop=extracts|templates|info&exintro=1&explaintext=1
    //      &exsentences=2&exlimit=20&tltemplates=Template:Infobox film&tllimit=500&inprop=url. A page is an article about a film if it has "templates" (the film
    //      infobox); "extract" is its opening sentences; "fullurl" is its link.
    //   3. Of the pages from step 1, take the only article about a film. If there are several: the only one with the movie's title; failing that, the only one of
    //      exactly the movie's year. (Other pages link to a film's IMDB page too: its soundtrack's, a sequel's, an article citing it.)
    //   4. Failing that, search (action=opensearch, limit=5) for "Title (YEAR film)", then "Title (film)", then "Title", judging each search's results as in step 2,
    //      and take the first page that is all of: an article about a film; of the movie's year, give or take one, going by the years in its title and the first 400
    //      characters of its opening (anything goes when the year is unknown); and titled as the movie is, once what is in brackets at the end of the page title is
    //      dropped and case, accents and punctuation are ignored (the title the page was found under, which can be a redirect, counts too).
    //   5. Otherwise there is no page ("") - which is the point: a search always finds something, and most films that get this far have no page. A failed call is
    //      null, never "".
    // Its remaining mistakes were films of the same title released within a year of each other, films whose year was not known, and film series pages. With a page
    // that well checked, the plot and the consensus could be read from it too.
    public static async Task<string?> GetWikipediaLink(Task<string?> wikidataWikipediaLinkTask, Func<Task<string?>>? search, CancellationToken cancellationToken)
    {
        string? wikidataWikipediaLink = await wikidataWikipediaLinkTask;

        return !string.IsNullOrEmpty(wikidataWikipediaLink)
            ? wikidataWikipediaLink
            : search == null
                ? null
                // An extra like the others, so a failed search is never an error for the page as a whole
                : await EndpointHelper.OrNullOnFailure(search, "Searching Wikipedia for the page to link to", cancellationToken);
    }

    // The plain text of the movie's English Wikipedia page (the one Wikidata names for it), which its plot and Rotten
    // Tomatoes critics consensus are read from (see WikipediaMovieHelper): "" when there is no such page, null when a
    // lookup failed. Both are extras, so a failed lookup is never an error for the page as a whole.
    public static async Task<string?> GetWikipediaPageText(Task<string?> wikidataWikipediaLinkTask, WikipediaHttpClient wikipediaHttpClient, CancellationToken cancellationToken)
    {
        string? wikipediaLink = await wikidataWikipediaLinkTask;
        if (string.IsNullOrEmpty(wikipediaLink))
        {
            return wikipediaLink;  // "" when there is no page, null when that lookup failed
        }

        string? pageTitle = WikipediaMovieHelper.GetPageTitle(wikipediaLink);
        if (pageTitle == null)
        {
            AppLog.Here().Warning($"Wikipedia link '{wikipediaLink}' is not an English Wikipedia page link.");
            return null;
        }

        return await EndpointHelper.OrNullOnFailure(
            () => wikipediaHttpClient.GetPageText(pageTitle, cancellationToken), $"Getting the text of the Wikipedia page '{pageTitle}'", cancellationToken);
    }
}
