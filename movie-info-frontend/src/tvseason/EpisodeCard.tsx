import Collapsible from "../shared/Collapsible";
import { PanelErrorBoundary } from "../shared/ErrorBoundary";
import ExpandableCard from "../shared/ExpandableCard";
import TvEpisodePanel from "../tvepisode/TvEpisodePanel";
import {
  displayDate,
  displayRuntime,
  displayText,
  getTmdbImageUrl,
} from "../utilities/utilities";
import { type TvSeasonEpisode, displayEpisodeType } from "./tvSeasonTypes";

interface EpisodeCardProps {
  episode: TvSeasonEpisode;
  // The TMDB id, IMDB id and name of the series, needed by the episode panel
  // the card expands into. (The season number comes with the episode.)
  tmdbTvSeriesId: number;
  tvSeriesImdbId: string;
  tvSeriesName: string;
  selected: boolean;
  deselecting: boolean;
  expanded: boolean;
  // Called when the Expand button is clicked; the caller navigates to the
  // episode's URL, which is what actually expands the card.
  onExpand: () => void;
}

function displayNames(people: { name: string }[]): string {
  return people.map((p) => p.name).join(", ");
}

function EpisodeCard({
  episode,
  tmdbTvSeriesId,
  tvSeriesImdbId,
  tvSeriesName,
  selected,
  deselecting,
  expanded,
  onExpand,
}: EpisodeCardProps) {
  const stillUrl = getTmdbImageUrl(episode.stillPath, "w185");
  const directors = displayNames(episode.directors);
  const writers = displayNames(episode.writers);
  const airDate = displayDate(episode.airDate);
  // Whichever of the two are known
  const runtimeAndType = [
    displayRuntime(episode.runtime),
    displayEpisodeType(episode.episodeType),
  ]
    .filter((value) => value !== "—")
    .join(" · ");

  return (
    <ExpandableCard
      className="episode-card"
      testId="episode-card"
      selected={selected}
      deselecting={deselecting}
      expanded={expanded}
    >
      {expanded ? (
        <PanelErrorBoundary
          what="TV episode"
          resetKey={`${String(tmdbTvSeriesId)}:${String(episode.seasonNumber)}:${String(episode.episodeNumber)}`}
        >
          <TvEpisodePanel
            tmdbTvSeriesId={tmdbTvSeriesId}
            seasonNumber={episode.seasonNumber}
            episodeNumber={episode.episodeNumber}
            tvSeriesImdbId={tvSeriesImdbId}
            tvSeriesName={tvSeriesName}
          />
        </PanelErrorBoundary>
      ) : (
        <>
          <div className="episode-card-top">
            {stillUrl ? (
              <img
                src={stillUrl}
                alt={episode.title}
                loading="lazy"
                className="episode-card-image"
              />
            ) : (
              <div className="episode-card-image episode-card-image-placeholder">
                No image
              </div>
            )}
            <div className="episode-card-details">
              <p className="episode-card-name">
                {String(episode.episodeNumber)}. {episode.title}
              </p>
              {airDate !== "—" && (
                <p className="episode-card-secondary">{airDate}</p>
              )}
              {runtimeAndType && (
                <p className="episode-card-secondary">{runtimeAndType}</p>
              )}
              {directors && (
                <p className="episode-card-secondary">
                  Directed by {directors}
                </p>
              )}
              {writers && (
                <p className="episode-card-secondary">Written by {writers}</p>
              )}
            </div>
          </div>
          {displayText(episode.tmdbOverview) !== "—" && (
            <Collapsible title="Plot">
              <p className="detail-prose">{episode.tmdbOverview}</p>
            </Collapsible>
          )}
          <button
            type="button"
            className="episode-card-expand"
            // Says which of the row's many "Expand" buttons this is
            aria-label={`Expand ${String(episode.episodeNumber)}. ${episode.title}`}
            onClick={onExpand}
          >
            Expand
          </button>
        </>
      )}
    </ExpandableCard>
  );
}

export default EpisodeCard;
