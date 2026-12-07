// Mirrors MovieInfoBackend's TvEpisodeViewModel (and child view models) as
// serialized by System.Text.Json: camelCase properties, enums as strings,
// DateOnly as "yyyy-MM-dd".

export interface TvEpisodeCast {
  id: string;
  tmdbId: number;
  name: string;
  originalName: string;
  profilePath: string | null;
  character: string;
  billedOrder: number;
}

export interface TvEpisodeCrew {
  tmdbId: number;
  name: string;
}

export interface TvEpisodeGuestStar {
  id: string;
  character: string;
  billedOrder: number;
  tmdbId: number;
  name: string;
  originalName: string;
  profilePath: string | null;
}

export interface TvEpisode {
  rated: string;
  omdbAverageEpisodeRuntimeNumber: number;
  omdbGenres: string;
  knownForActors: string;
  omdbOverview: string;
  imdbRating: string;
  imdbVotes: string;
  imdbId: string;
  airDate: string | null;
  episodeNumber: number;
  episodeType: string;
  title: string;
  tmdbOverview: string;
  runtime: number | null;
  seasonNumber: number;
  stillPath: string | null;
  cast: TvEpisodeCast[];
  directors: TvEpisodeCrew[];
  writers: TvEpisodeCrew[];
  guestStars: TvEpisodeGuestStar[];
}

// A Google search for the episode, for when its IMDB page is unknown. The
// query is `imdb "<TV series name>" season <N> episode <M> "<episode title>"`
// (spaces become "+").
export function tvEpisodeGoogleSearchUrl(
  tvSeriesName: string,
  seasonNumber: number,
  episodeNumber: number,
  episodeTitle: string,
): string {
  const params = new URLSearchParams({
    q: `imdb "${tvSeriesName}" season ${String(seasonNumber)} episode ${String(episodeNumber)} "${episodeTitle}"`,
  });
  return `https://www.google.com/search?${params.toString()}`;
}
