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

// Newest first, with undated credits (usually unreleased) at the end.
export function sortByDateDescending<T>(
  credits: T[],
  getDate: (credit: T) => string | null,
): T[] {
  return [...credits].sort((a, b) =>
    (getDate(b) ?? "").localeCompare(getDate(a) ?? ""),
  );
}
