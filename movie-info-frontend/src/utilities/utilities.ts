import {
  MediaTypes,
  type MediaType,
  SEARCH_TYPE_LABELS,
  TMDB_IMAGE_BASE_URL,
} from "./constants";

export function canHaveMoviePanel(mediaType: MediaType | null): boolean {
  return (
    mediaType == MediaTypes.Movie ||
    mediaType == MediaTypes.TvMovie ||
    mediaType == MediaTypes.TvSpecial ||
    mediaType == MediaTypes.TvShort ||
    mediaType == MediaTypes.Short ||
    mediaType == MediaTypes.Video
  );
}

export function canHaveTvSeriesPanel(mediaType: MediaType | null): boolean {
  return (
    mediaType == MediaTypes.TvSeries || mediaType == MediaTypes.TvMiniSeries
  );
}

// Only people have a null media type, but check both to be safe.
export function canHavePersonPanel(
  isPerson: boolean,
  mediaType: MediaType | null,
): boolean {
  return isPerson && mediaType == null;
}

export function getSearchTypeLabel(searchType: number | string | null): string {
  if (searchType == null) return "—";
  return typeof searchType === "number"
    ? (SEARCH_TYPE_LABELS[searchType] ?? String(searchType))
    : searchType;
}

// OMDB uses "N/A" for missing values, and the backend substitutes empty
// strings when OMDB returns nothing at all.
export function displayText(value: string | number | null | undefined): string {
  if (value == null) return "—";
  const text = String(value).trim();
  return text === "" || text === "N/A" ? "—" : text;
}

// A whole number of US dollars, e.g. "$25,000,000"; "—" when there is no
// amount (TMDB sends 0 for an unknown budget or revenue).
export function displayMoney(value: number): string {
  return value > 0
    ? new Intl.NumberFormat("en-US", {
        style: "currency",
        currency: "USD",
        maximumFractionDigits: 0,
      }).format(value)
    : "—";
}

// TMDB has no runtime (null) for many TV episodes
export function displayRuntime(minutes: number | null): string {
  if (minutes === null || minutes <= 0) return "—";
  const hours = Math.floor(minutes / 60);
  const mins = minutes % 60;
  return hours > 0 ? `${String(hours)}h ${String(mins)}m` : `${String(mins)}m`;
}

// OMDB genre names (lowercased) that differ from TMDB's name for the same genre.
const OMDB_GENRE_ALIASES: Record<string, string> = {
  "sci-fi": "Science Fiction",
};

// OMDB and TMDB each supply a comma-separated genre list; merge them,
// preferring TMDB's spelling of each genre.
export function displayGenres(tmdbGenres: string, omdbGenres: string): string {
  const genres = new Map<string, string>();
  for (const genreList of [tmdbGenres, omdbGenres]) {
    if (displayText(genreList) === "—") continue;
    for (const genre of genreList.split(",")) {
      const trimmed = genre.trim();
      const name = OMDB_GENRE_ALIASES[trimmed.toLowerCase()] ?? trimmed;
      const key = name.toLowerCase();
      if (name !== "" && !genres.has(key)) {
        genres.set(key, name);
      }
    }
  }
  return displayText([...genres.values()].join(", "));
}

export function displayDate(isoDate: string | null): string {
  if (isoDate == null || !/^\d{4}-\d{2}-\d{2}$/.test(isoDate)) {
    return displayText(isoDate);
  }
  return new Date(`${isoDate}T00:00:00Z`).toLocaleDateString("en-US", {
    timeZone: "UTC",
    dateStyle: "medium",
  });
}

interface CalendarDate {
  year: number;
  month: number;
  day: number;
}

function parseIsoDate(isoDate: string): CalendarDate | null {
  const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(isoDate);
  if (!match) return null;
  const [year, month, day] = match.slice(1).map(Number);
  return { year, month, day };
}

// A person's age in whole years, rounded down: at their death if they have
// died, otherwise as of `today` in the user's own time zone. Null when the age
// can't be known (no birthday, or a date that can't be read) or would be
// negative.
export function getAge(
  birthday: string | null,
  deathday: string | null,
  today: Date = new Date(),
): number | null {
  if (birthday == null) return null;
  const born = parseIsoDate(birthday);
  const until =
    deathday == null
      ? {
          year: today.getFullYear(),
          month: today.getMonth() + 1,
          day: today.getDate(),
        }
      : parseIsoDate(deathday);
  if (!born || !until) return null;

  const hadBirthdayThatYear =
    until.month > born.month ||
    (until.month === born.month && until.day >= born.day);
  const age = until.year - born.year - (hadBirthdayThatYear ? 0 : 1);
  return age < 0 ? null : age;
}

// e.g. "(49)", or "(<1)" for someone who has not reached their first birthday.
export function displayAge(age: number): string {
  return `(${age < 1 ? "<1" : String(age)})`;
}

export function getTmdbImageUrl(
  path: string | null,
  size: "w92" | "w185" | "w300" | "w500",
): string | null {
  return path ? `${TMDB_IMAGE_BASE_URL}/${size}${path}` : null;
}

// IMDb's image URLs arrive naming the full-size original (often a megabyte
// or more), but its image server makes any size on request: what stands
// between "._V1_" and the extension says which ("UX480" is 480 pixels wide,
// "UY360" 360 pixels high). Returns the `src` and `srcSet` of an <img> that
// is shown `shownPixels` wide or high (whichever `side` says), so that the
// browser downloads the image at that size, or at two or three times it on a
// screen of that pixel density. The image is never asked for at more than
// its own size (the server would scale it up), and a URL of another form is
// used as it is.
export function getImdbImageSources(
  image: { imageURL: string; width: number; height: number },
  side: "width" | "height",
  shownPixels: number,
): { src: string; srcSet?: string } {
  const sizeMarker = /\._V1_[^/]*(\.\w+)$/;
  if (!sizeMarker.test(image.imageURL)) return { src: image.imageURL };

  const candidates: string[] = [];
  for (const density of [1, 2, 3]) {
    const pixels = shownPixels * density;
    if (image[side] <= pixels) {
      candidates.push(`${image.imageURL} ${String(density)}x`);
      break;
    }
    const url = image.imageURL.replace(
      sizeMarker,
      `._V1_${side === "width" ? "UX" : "UY"}${String(pixels)}_$1`,
    );
    candidates.push(`${url} ${String(density)}x`);
  }
  return {
    // For browsers without srcSet: the size for the commonest screens
    src: (candidates[1] ?? candidates[0]).replace(/ \dx$/, ""),
    srcSet: candidates.join(", "),
  };
}

// Which detail panel (and therefore which URL path) a search result opens.
// The segment doubles as the route path, e.g. "/movie/tt0111161".
export type PanelKind = "movie" | "tvseries" | "person";

// A detail panel's item is identified by IMDB id when opened from a search
// result (e.g. "tt0111161", "nm0000151"), but by TMDB id when opened from a
// card inside another panel (a movie's cast, a person's credits, ...), since
// TMDB's credits only carry its own ids. Both travel in the same URL segment
// and panel prop, told apart by their form: IMDB ids have a two-letter prefix,
// TMDB ids are bare numbers.
export function isTmdbId(itemId: string): boolean {
  return /^\d+$/.test(itemId);
}

// The query string that asks a detail API (/api/movie etc.) for an item, e.g.
// "imdbId=tt0111161" or "tmdbId=278".
export function detailIdQuery(itemId: string): string {
  return new URLSearchParams(
    isTmdbId(itemId) ? { tmdbId: itemId } : { imdbId: itemId },
  ).toString();
}

export function getPanelKind(
  searchType: number | string | null,
  mediaType: MediaType | null,
): PanelKind | null {
  if (canHaveMoviePanel(mediaType)) return "movie";
  if (canHaveTvSeriesPanel(mediaType)) return "tvseries";
  const isPerson = getSearchTypeLabel(searchType) === "Person";
  if (canHavePersonPanel(isPerson, mediaType)) return "person";
  return null;
}

// The search query travels with every route as `?q=` so that the results grid
// can be rebuilt when a detail URL is loaded directly, and so that in-app and
// browser back both land on the same results.
function querySuffix(query: string): string {
  return query ? `?${new URLSearchParams({ q: query }).toString()}` : "";
}

export function searchPath(query: string): string {
  return `/search${querySuffix(query)}`;
}

// The current URL with some query parameters added, replaced (string) or
// removed (null). Used to select a card within an already open panel, e.g.
// `?tmdbTvSeriesId=95&seasonNumber=1`, without disturbing the rest.
export function withQueryParams(
  pathname: string,
  search: string,
  updates: Record<string, string | null>,
): string {
  const params = new URLSearchParams(search);
  for (const [name, value] of Object.entries(updates)) {
    if (value === null) {
      params.delete(name);
    } else {
      params.set(name, value);
    }
  }
  const suffix = params.toString();
  return suffix ? `${pathname}?${suffix}` : pathname;
}

// Reads a positive integer query parameter such as a season number.
export function getIntParam(
  params: URLSearchParams,
  name: string,
): number | null {
  const value = params.get(name);
  if (value === null || !/^\d+$/.test(value)) return null;
  return Number(value);
}

// A results card without a detail panel, highlighted in place.
export function selectedCardPath(query: string, itemId: string): string {
  return withQueryParams("/search", querySuffix(query), { selected: itemId });
}

// The URL of an item's detail panel; `itemId` is an IMDB or TMDB id (see
// isTmdbId).
export function detailPath(
  panelKind: PanelKind,
  itemId: string,
  query: string,
): string {
  return `/${panelKind}/${encodeURIComponent(itemId)}${querySuffix(query)}`;
}

// The login page's URL for someone who asked for a page that needs a login:
// the page asked for (its path, query and all) travels along as `returnTo`,
// which is where a successful login then goes. The app's start page is not
// worth naming, since that is where a login goes anyway.
export function loginPath(returnTo: string): string {
  return returnTo === "/"
    ? "/login"
    : `/login?${new URLSearchParams({ returnTo }).toString()}`;
}

// The page to go to after a login, from the login page's `returnTo`
// parameter, or null when it names none. Anyone can write a link to the login
// page, so only a path within the app counts: one slash and then anything but
// a second slash or a backslash, which browsers read as the start of another
// site's address ("//example.com"). A full address ("https://…") does not
// start with a slash at all. The login page itself is nowhere to return to
// either.
export function getReturnPath(returnTo: string | null): string | null {
  if (returnTo === null || !/^\/(?![/\\])/.test(returnTo)) return null;
  return /^\/login(?:[/?#]|$)/.test(returnTo) ? null : returnTo;
}

// If the plain text error body is longer than this, it's not a message meant for the
// user (a proxy's error page, a stack trace), so it is not shown.
const MAX_PLAIN_TEXT_ERROR_LENGTH = 200;

// The message carried by an error response, if any. MovieInfoBackend returns
// `Results.NotFound("...")`, which serializes as a JSON string; other errors
// come as JSON objects (e.g. `{ message }`, or ASP.NET problem details (whose
// `detail` says more than its `title`, which only names the status). or as
// plain text. A web page (which is what a proxy in front of the backend answers with when
// the backend is down) carries no message.
export async function getErrorResponseMessage(
  response: Response,
): Promise<string | null> {
  const text = (await response.text().catch(() => "")).trim();
  if (text === "") return null;
  try {
    const body: unknown = JSON.parse(text);
    if (typeof body === "string") return body || null;
    if (isJsonObject(body)) {
      for (const key of ["message", "error", "detail", "title"]) {
        const value = body[key];
        if (typeof value === "string" && value !== "") return value;
      }
    }
    return null;
  } catch {
    const isWebPage =
      text.startsWith("<") ||
      (response.headers.get("Content-Type") ?? "").includes("html");
    return isWebPage || text.length > MAX_PLAIN_TEXT_ERROR_LENGTH ? null : text;
  }
}

// What a failed response means when its status alone says what went wrong,
// and what to do about it, whatever was being loaded. Null for any other
// status.
function describeFailedStatus(action: string, status: number): string | null {
  switch (status) {
    case 401:
      return `${action} failed because you are not logged in, or your login has expired. Please log in again.`;
    case 403:
      // The backend only reads an account's permissions at login
      return `${action} failed because your account has not been enabled for this. If it has been enabled since you logged in, please log out and log in again.`;
    case 429:
      return `${action} failed because of too many requests in a short time. Please wait a moment and try again.`;
    default:
      return null;
  }
}

// A sentence (or two) describing a failed response, e.g.
// "Loading movie failed with status 404: Movie 'tt1' was not found."
export async function describeFailedResponse(
  action: string,
  response: Response,
): Promise<string> {
  const known = describeFailedStatus(action, response.status);
  if (known !== null) return known;
  const status = `${action} failed with status ${String(response.status)}`;
  const message = await getErrorResponseMessage(response);
  if (message === null) return `${status}.`;
  return `${status}: ${message}${/[.!?]$/.test(message) ? "" : "."}`;
}

// describeFailedResponse followed by advice on what to do next, unless it
// already says what to do next. Retrying can't help when the item doesn't exist (404), so
// that case suggests searching for something else instead. The backend
// answers 502 or 503 when one of the sites it gets its data from (IMDB, TMDB,
// ...) is down or failing, which a later try may well find working again.
export async function describeFailedLoad(
  action: string,
  response: Response,
): Promise<string> {
  const known = describeFailedStatus(action, response.status);
  if (known !== null) return known;
  if (response.status === 502 || response.status === 503) {
    return `${action} failed because a data source it needs is unavailable. Please try again in a moment.`;
  }
  const advice =
    response.status === 404
      ? "Please try another search."
      : "Please try again.";
  return `${await describeFailedResponse(action, response)} ${advice}`;
}

// A sentence describing a request that threw an exception instead of being answered.
// fetch() throws a TypeError when the server can't be reached at all; anything
// else here is an answer that couldn't be read (e.g. a web page where JSON
// was expected).
// It is also what checking an answer's form throws (see
// UnexpectedAnswerError).
export function describeFailedRequest(action: string, error: unknown): string {
  return error instanceof TypeError
    ? `${action} failed because the server could not be reached. Please check your connection and try again.`
    : `${action} failed because the server's answer could not be read. Please try again.`;
}

// Thrown for an answer that was read, but is not what was asked for (a list
// where an item was expected, say), so that it is reported like an answer
// that couldn't be read (see describeFailedRequest) instead of breaking
// whatever goes on to show it.
export class UnexpectedAnswerError extends Error {
  constructor(expected: string) {
    super(`The server's answer was not ${expected}.`);
    this.name = "UnexpectedAnswerError";
  }
}

export function isJsonObject(value: unknown): value is Record<string, unknown> {
  return value !== null && typeof value === "object" && !Array.isArray(value);
}

// Whether a URL that came in as data is an ordinary web address. Anything
// else (javascript:, data:, a path within this site...) must not become a
// link: the homepages are entered by TMDB's contributors, i.e. by anyone.
export function isWebUrl(url: string): boolean {
  try {
    const protocol = new URL(url).protocol;
    return protocol === "https:" || protocol === "http:";
  } catch {
    return false; // not a full URL at all
  }
}
