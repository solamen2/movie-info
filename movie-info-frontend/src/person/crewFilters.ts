// The buttons that narrow a person's crew credits down to one role. The
// roles are picked out the same way the backend does for a title's
// Directors and Writers (see MovieViewModel and TvEpisodeViewModel); a TV
// series' creators come from TMDB's own list there, which the person's
// credits name with the job "Creator".

export const NO_CREW_FILTER = "No filter";

interface CrewCredit {
  department: string;
  job: string;
}

const CREW_FILTERS: Partial<Record<string, (credit: CrewCredit) => boolean>> = {
  Director: (credit) => credit.job === "Director",
  Writer: (credit) => credit.department === "Writing",
  Creator: (credit) => credit.job === "Creator",
};

export const MOVIE_CREW_FILTERS = [NO_CREW_FILTER, "Director", "Writer"];
export const TV_SERIES_CREW_FILTERS = [
  NO_CREW_FILTER,
  "Director",
  "Writer",
  "Creator",
];

// Whether a title is left by the filter: one of the person's jobs on it (its
// crew credits, see groupByTitle) has to be in the role.
export function matchesCrewFilter(
  filter: string,
  credits: CrewCredit[],
): boolean {
  const isInRole = CREW_FILTERS[filter];
  return isInRole === undefined || credits.some(isInRole);
}

// What a filter's button says: the role and how many of the titles it
// leaves, e.g. "Director (5)"; "No filter" stands alone.
export function crewFilterLabel(
  filter: string,
  titles: CrewCredit[][],
): string {
  if (filter === NO_CREW_FILTER) return filter;
  const count = titles.filter((credits) =>
    matchesCrewFilter(filter, credits),
  ).length;
  return `${filter} (${String(count)})`;
}
