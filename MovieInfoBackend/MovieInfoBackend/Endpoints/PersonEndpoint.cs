using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using MovieInfoBackend.DataModels;
using MovieInfoBackend.Helpers;
using static MovieInfoBackend.Helpers.ProgramConstants;  // for ApiRoutePrefix
using MovieInfoBackend.ViewModels;

namespace MovieInfoBackend.Endpoints;

public class PersonEndpoint
{
    public const string CachePrefix = "person-";

    public static void Map(WebApplication app)
    {
        app.MapGet($"{ApiRoutePrefix}/person", [Authorize]
        async (
                string? imdbId,
                int? tmdbId,
                [FromServices] SuggestionHttpClient suggestionHttpClient,
                [FromServices] TmdbHttpClient tmdbHttpClient,
                [FromServices] WikipediaHttpClient wikipediaHttpClient,
                [FromServices] WikidataHttpClient wikidataHttpClient,
                [FromServices] OscarsHttpClient oscarsHttpClient,
                [FromServices] IMemoryCache cache,
                CancellationToken cancellationToken) =>  // cancelled when the caller goes away, which ends the lookups
            {
                if (imdbId == null)
                {
                    imdbId = await EndpointHelper.GetImdbId(tmdbId, CachePrefix, cache, async id => (await tmdbHttpClient.GetPersonExternalIds(id, cancellationToken))?.ImdbId);
                    if (imdbId == null)
                    {
                        return EndpointHelper.NoImdbId("Person", tmdbId);
                    }
                }
                else if (!ImdbIdHelper.IsPersonId(imdbId))
                {
                    return EndpointHelper.InvalidImdbId("nm");
                }
                else
                {
                    // The IMDB ID says who it is. A TMDB ID sent along with it is not used (see MovieEndpoint for why).
                    tmdbId = null;
                }

                string personCacheKey = CachePrefix + imdbId;
                if (cache.TryGetValue(personCacheKey, out IResult? cachedPerson) && cachedPerson != null)
                {
                    return cachedPerson;
                }

                // Everything is asked for at once, as far as that goes: some lookups need the answer to another first
                Task<SuggestionViewModel?> suggestionTask = SuggestionEndpoint.GetSuggestionViewModel(imdbId, suggestionHttpClient, cache, cancellationToken);
                Task<OscarsViewModel?> oscarsTask = OscarsEndpoint.GetOscarsViewModel(oscarsHttpClient, cancellationToken);
                // Wikidata knows the person's Wikipedia page by their IMDB ID, which is exact (a search by name can land on someone else of that name)
                Task<string?> wikidataWikipediaLinkTask = MovieEndpoint.GetWikidataWikipediaLink(imdbId, wikidataHttpClient, cancellationToken);
                if ((tmdbId ?? (await tmdbHttpClient.GetFindByImdbIdResults(imdbId, cancellationToken))?.PersonResults?.FirstOrDefault()?.TmdbId) is not int tmdbPersonId)
                {
                    return Results.NotFound($"Person for search '{imdbId}' was not found in the TMDB.");
                }
                // One call: the credits and the images come with the person (see TmdbHttpClient.GetPerson)
                Task<TmdbPersonResponseDataModel?> tmdbPersonTask = tmdbHttpClient.GetPerson(tmdbPersonId, cancellationToken);
                // Without a page from Wikidata, Wikipedia is searched by the name from the suggestion, so that lookup can only start once the suggestion is in
                SuggestionViewModel? suggestion = await suggestionTask;
                // The link is "" when Wikipedia has no page for the person, null when the lookup failed (or had no name to search for)
                Task<string?> wikipediaLinkTask = MovieEndpoint.GetWikipediaLink(wikidataWikipediaLinkTask,
                    suggestion == null ? null : () => wikipediaHttpClient.GetPersonLink(suggestion.Name, cancellationToken), cancellationToken);

                await Task.WhenAll(oscarsTask, tmdbPersonTask, wikipediaLinkTask);

                TmdbPersonResponseDataModel? tmdbPerson = await tmdbPersonTask;
                TmdbPersonMovieCreditsResponseDataModel? tmdbMovieCredits = tmdbPerson?.MovieCredits;
                TmdbPersonTvSeriesCreditsResponseDataModel? tmdbTvSeriesCredits = tmdbPerson?.TvSeriesCredits;
                TmdbPersonImagesResponseDataModel? tmdbImages = tmdbPerson?.Images;
                if (suggestion == null || tmdbPerson == null || tmdbMovieCredits == null || tmdbTvSeriesCredits == null || tmdbImages == null)
                {
                    return EndpointHelper.SourceDataUnavailable("person", "IMDB or the TMDB", imdbId,
                        (suggestion, "IMDB suggestion"), (tmdbPerson, "TMDB details"), (tmdbMovieCredits, "TMDB movie credits"),
                        (tmdbTvSeriesCredits, "TMDB TV series credits"), (tmdbImages, "TMDB images"));
                }

                // The link and the Oscars are extras, which the page does without when they are null: that is how each of them says that its lookup failed
                OscarsViewModel? oscars = await oscarsTask;
                string? wikipediaLink = await wikipediaLinkTask;

                return cache.CacheJson(personCacheKey, new PersonViewModel(suggestion,
                                                                           tmdbPerson,
                                                                           tmdbMovieCredits,
                                                                           tmdbTvSeriesCredits,
                                                                           tmdbImages,
                                                                           wikipediaLink,
                                                                           // Null only when the Oscars data is unavailable; a person without awards gets an empty list
                                                                           oscars == null ? null : OscarAwardsHelper.ForPerson(oscars, suggestion.ItemID, suggestion.Name)),
                                       isComplete: oscars != null && wikipediaLink != null);
            }
        )
        .WithSummary("Person")
        .WithDescription("Searches IMDB, TMDB, Wikipedia, Wikidata, and the Academy Awards for detailed information on people, looked up by IMDB ID or by TMDB ID.")
        .RequireAuthorization(ProgramConstants.LoggedInUsersOnlyPolicyName)
        .RequireAuthorization(ProgramConstants.SearchUsersOnlyPolicyName)
        .RequireRateLimiting(ProgramConstants.TokenRateLimiterPolicyName)
        .SourceFailuresAsBadGateway("person")
        .CachedByBrowser(ProgramConfig.BrowserCacheTimeForDetails);
    }
}
