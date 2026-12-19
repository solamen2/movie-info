import type { OscarAward } from "../oscars/oscarTypes";
import type { TmdbGender } from "../shared/sharedTypes";
import type { SuggestionImage } from "../suggestion/SuggestionSearchCard";

// Mirrors MovieInfoBackend's PersonViewModel (and child view models) as
// serialized by System.Text.Json: camelCase properties, enums as strings.

export interface PersonMovieCast {
  id: string;
  tmdbId: number;
  title: string;
  originalTitle: string;
  posterPath: string | null;
  releaseDate: string | null;
  character: string;
}

export interface PersonMovieCrew {
  id: string;
  tmdbId: number;
  title: string;
  originalTitle: string;
  posterPath: string | null;
  releaseDate: string | null;
  department: string;
  job: string;
}

export interface PersonTvSeriesCast {
  id: string;
  tmdbId: number;
  originalName: string;
  posterPath: string | null;
  firstAirDate: string | null;
  name: string;
  character: string;
  episodeCount: number;
  firstCreditAirDate: string | null;
}

export interface PersonTvSeriesCrew {
  id: string;
  tmdbId: number;
  originalName: string;
  posterPath: string | null;
  firstAirDate: string | null;
  name: string;
  department: string;
  episodeCount: number | null;
  firstCreditAirDate: string | null;
  job: string;
}

export interface PersonProfileImage {
  id: string;
  height: number;
  filePath: string;
  width: number;
}

export interface Person {
  image: SuggestionImage | null;
  imdbId: string;
  name: string;
  imdbRank: number | null;
  knownForMovies: string | null;
  alsoKnownAs: string[];
  biography: string | null;
  birthday: string | null;
  deathday: string | null;
  gender: TmdbGender;
  homepage: string | null;
  // "" when Wikipedia has no page for the person, null when the lookup failed
  wikipediaLink: string | null;
  // Empty when the person has none; null only when the Oscars data could not
  // be loaded
  oscars: OscarAward[] | null;
  knownForDepartment: string | null;
  placeOfBirth: string | null;
  movieCastCredits: PersonMovieCast[];
  movieCrewCredits: PersonMovieCrew[];
  tvSeriesCastCredits: PersonTvSeriesCast[];
  tvSeriesCrewCredits: PersonTvSeriesCrew[];
  profileImages: PersonProfileImage[];
}

export function imdbNameUrl(imdbId: string): string {
  return `https://www.imdb.com/name/${imdbId}`;
}

// A person's credits by title, in the order the titles first appear. TMDB
// lists a crew credit for every job a person had on a title, and a cast
// credit for every character, each of which would otherwise be a card of its
// own for the same movie or TV series; one card stands for the whole group
// (see CreditCard).
export function groupByTitle<T extends { tmdbId: number }>(
  credits: T[],
): T[][] {
  const groups = new Map<number, T[]>();
  for (const credit of credits) {
    const group = groups.get(credit.tmdbId);
    if (group) {
      group.push(credit);
    } else {
      groups.set(credit.tmdbId, [credit]);
    }
  }
  return [...groups.values()];
}

// What the person did in a title, from all their credits in it: the distinct
// characters or jobs, in alphabetical order (so that the text is the same
// whichever order they arrive in), e.g. "Director, Producer".
export function displayRoles(
  credits: ({ character: string } | { job: string })[],
): string {
  const roles = credits
    .map((credit) => ("character" in credit ? credit.character : credit.job))
    .filter((role) => role !== "");
  return [...new Set(roles)]
    .toSorted((a, b) => a.localeCompare(b, "en"))
    .join(", ");
}

// When the person first appeared in (or worked on) a TV series, going by all
// their credits in it: the earliest of the credits' own dates, or null when
// none has one.
export function firstCreditAirDate(
  credits: { firstCreditAirDate: string | null }[],
): string | null {
  return (
    credits
      .map((credit) => credit.firstCreditAirDate)
      .filter((date) => date !== null)
      .toSorted()
      .at(0) ?? null
  );
}

// Newest first, with undated credits (usually unreleased) at the end.
export function sortByDateDescending<T>(
  credits: T[],
  getDate: (credit: T) => string | null,
): T[] {
  return credits.toSorted((a, b) =>
    (getDate(b) ?? "").localeCompare(getDate(a) ?? ""),
  );
}
