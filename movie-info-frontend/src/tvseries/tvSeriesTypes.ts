import type { AspectRatio, WatchProvider } from "../shared/sharedTypes";
import type { SuggestionImage } from "../suggestion/SuggestionSearchCard";

// Mirrors MovieInfoBackend's TvSeriesViewModel (and child view models) as
// serialized by System.Text.Json: camelCase properties, enums as strings,
// DateOnly as "yyyy-MM-dd".

export interface TvSeriesCreator {
  tmdbId: number;
  name: string;
}

export interface TvSeriesSeason {
  id: string;
  firstAirDate: string | null;
  episodeCount: number;
  name: string;
  overview: string;
  posterPath: string | null;
  seasonNumber: number;
}

export interface TvSeriesNetwork {
  id: string;
  logoPath: string | null;
  name: string;
  originCountry: string;
}

export interface TvSeriesCast {
  id: string;
  tmdbId: number;
  name: string;
  originalName: string;
  profilePath: string | null;
  characters: string[];
  totalEpisodeCount: number;
  billedOrder: number;
}

export interface TvSeries {
  image: SuggestionImage | null;
  imdbId: string;
  name: string;
  imdbRank: number | null;
  knownForActors: string | null;
  years: string | null;
  rated: string;
  omdbAverageEpisodeRuntimeNumber: number;
  omdbGenres: string;
  omdbOverview: string;
  imdbRating: string;
  imdbVotes: string;
  creators: TvSeriesCreator[];
  tmdbEpisodeRunTimes: number[];
  firstAirDate: string | null;
  tmdbGenres: string;
  homepage: string | null;
  // "" when Wikipedia has no page for the TV series, null when the lookup failed
  wikipediaLink: string | null;
  // From Wikidata: empty when it lists none for the TV series, null when the
  // lookup failed
  aspectRatios: AspectRatio[] | null;
  tmdbId: number;
  lastAirDate: string | null;
  nextAirDate: string | null;
  networks: TvSeriesNetwork[];
  numberOfEpisodes: number | null;
  numberOfSeasons: number;
  originCountries: string;
  originLanguage: string;
  originalName: string;
  tmdbOverview: string;
  productionCountries: string;
  seasons: TvSeriesSeason[];
  spokenLanguages: string;
  status: string;
  tagline: string;
  tvSeriesType: string;
  cast: TvSeriesCast[];
  watchProvidersBuy: WatchProvider[];
  watchProvidersFlatrate: WatchProvider[];
  watchProvidersRent: WatchProvider[];
}

export function displayEpisodeCount(count: number): string {
  return `${String(count)} ${count === 1 ? "episode" : "episodes"}`;
}

// TMDB lists specials as season 0; show them after the numbered seasons.
export function sortSeasons(seasons: TvSeriesSeason[]): TvSeriesSeason[] {
  const seasonSortKey = (s: TvSeriesSeason) =>
    s.seasonNumber === 0 ? Number.MAX_SAFE_INTEGER : s.seasonNumber;
  return [...seasons].sort((a, b) => seasonSortKey(a) - seasonSortKey(b));
}
