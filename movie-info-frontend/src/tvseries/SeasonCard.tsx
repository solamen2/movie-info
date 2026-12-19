import Collapsible from "../shared/Collapsible";
import { PanelErrorBoundary } from "../shared/ErrorBoundary";
import ExpandableCard from "../shared/ExpandableCard";
import TvSeasonPanel from "../tvseason/TvSeasonPanel";
import {
  displayDate,
  displayText,
  getTmdbImageUrl,
} from "../utilities/utilities";
import { type TvSeriesSeason, displayEpisodeCount } from "./tvSeriesTypes";

interface SeasonCardProps {
  season: TvSeriesSeason;
  // The TMDB id, IMDB id and name of the series, needed by the season panel
  // the card expands into.
  tmdbTvSeriesId: number;
  tvSeriesImdbId: string;
  tvSeriesName: string;
  selected: boolean;
  deselecting: boolean;
  expanded: boolean;
  // Called when the Expand button is clicked; the caller navigates to the
  // season's URL, which is what actually expands the card.
  onExpand: () => void;
}

function SeasonCard({
  season,
  tmdbTvSeriesId,
  tvSeriesImdbId,
  tvSeriesName,
  selected,
  deselecting,
  expanded,
  onExpand,
}: SeasonCardProps) {
  const posterUrl = getTmdbImageUrl(season.posterPath, "w185");

  return (
    <ExpandableCard
      className="season-card"
      testId="season-card"
      selected={selected}
      deselecting={deselecting}
      expanded={expanded}
    >
      {expanded ? (
        <PanelErrorBoundary
          what="TV season"
          resetKey={`${String(tmdbTvSeriesId)}:${String(season.seasonNumber)}`}
        >
          <TvSeasonPanel
            tmdbTvSeriesId={tmdbTvSeriesId}
            seasonNumber={season.seasonNumber}
            tvSeriesImdbId={tvSeriesImdbId}
            tvSeriesName={tvSeriesName}
          />
        </PanelErrorBoundary>
      ) : (
        <>
          <div className="season-card-top">
            {posterUrl ? (
              <img
                src={posterUrl}
                alt={season.name}
                loading="lazy"
                className="season-card-image"
              />
            ) : (
              <div className="season-card-image season-card-image-placeholder">
                No image
              </div>
            )}
            <div className="season-card-details">
              <p className="season-card-name">{season.name}</p>
              <p className="season-card-secondary">
                {displayEpisodeCount(season.episodeCount)}
              </p>
              {displayDate(season.firstAirDate) !== "—" && (
                <p className="season-card-secondary">
                  {displayDate(season.firstAirDate)}
                </p>
              )}
            </div>
          </div>
          {displayText(season.overview) !== "—" && (
            <Collapsible title="Overview">
              <p className="detail-prose">{season.overview}</p>
            </Collapsible>
          )}
          <button
            type="button"
            className="season-card-expand"
            // Says which of the row's many "Expand" buttons this is
            aria-label={`Expand ${season.name}`}
            onClick={onExpand}
          >
            Expand
          </button>
        </>
      )}
    </ExpandableCard>
  );
}

export default SeasonCard;
