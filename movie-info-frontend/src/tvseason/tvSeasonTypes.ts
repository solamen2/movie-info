import type { WatchProvider } from "../shared/sharedTypes";
import type { TvSeriesNetwork } from "../tvseries/tvSeriesTypes";

// Mirrors MovieInfoBackend's TvSeasonViewModel (and child view models) as
// serialized by System.Text.Json: camelCase properties, enums as strings,
// DateOnly as "yyyy-MM-dd".

export interface TvSeasonEpisodeCrew {
  name: string;
}

// An episode as listed at the season level; TvEpisode (in ../tvepisode) is the
// fuller record loaded once an episode is selected.
export interface TvSeasonEpisode {
  id: string;
  airDate: string | null;
  episodeNumber: number;
  episodeType: string;
  title: string;
  tmdbOverview: string;
  runtime: number | null;
  seasonNumber: number;
  stillPath: string | null;
  directors: TvSeasonEpisodeCrew[];
  writers: TvSeasonEpisodeCrew[];
}

export interface TvSeason {
  firstAirDate: string | null;
  episodes: TvSeasonEpisode[];
  name: string;
  networks: TvSeriesNetwork[];
  tmdbOverview: string;
  posterPath: string | null;
  seasonNumber: number;
  watchProvidersBuy: WatchProvider[];
  watchProvidersFlatrate: WatchProvider[];
  watchProvidersRent: WatchProvider[];
  numberOfEpisodes: number;
}

// TMDB episode types are lowercase identifiers such as "standard", "finale"
// and "mid_season".
export function displayEpisodeType(episodeType: string | null): string {
  if (!episodeType) return "—";
  return episodeType
    .split("_")
    .map((word) => word.charAt(0).toUpperCase() + word.slice(1))
    .join(" ");
}

export function displaySeasonEpisode(
  seasonNumber: number,
  episodeNumber: number,
): string {
  return `Season ${String(seasonNumber)}, Episode ${String(episodeNumber)}`;
}
