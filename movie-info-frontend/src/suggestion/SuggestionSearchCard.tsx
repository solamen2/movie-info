import MoviePanel from "../movie/MoviePanel";
import PersonPanel from "../person/PersonPanel";
import { PanelErrorBoundary } from "../shared/ErrorBoundary";
import ExpandableCard from "../shared/ExpandableCard";
import TvSeriesPanel from "../tvseries/TvSeriesPanel";
import { type MediaResultType, type MediaType } from "../utilities/constants";
import {
  canHaveTvSeriesPanel,
  displayText,
  getImdbImageSources,
  getSearchTypeLabel,
  type PanelKind,
} from "../utilities/utilities";

export interface SuggestionImage {
  height: number;
  imageURL: string;
  width: number;
}

export interface Suggestion {
  image: SuggestionImage | null;
  itemID: string;
  name: string;
  searchType: number | null;
  mediaType: MediaResultType | null;
  rank: number | null;
  knownFor: string | null;
  year: number | null;
  years: string | null;
}

interface SuggestionSearchCardProps {
  item: Suggestion;
  selected: boolean;
  deselecting?: boolean;
  // When true the card has grown into a full detail panel (currently movies,
  // TV series, and people).
  expanded?: boolean;
  mediaType: MediaType | null;
  // Which detail panel this card grows into, or null for cards that only
  // highlight when selected.
  panelKind: PanelKind | null;
  // See ExpandableCard
  growIn?: boolean;
  // A stand-in for an item that isn't among the results (see SuggestionSearch)
  // shows nothing of its own: it is only ever seen collapsed for the moment a
  // panel shrinks into the card inside another panel that opened it.
  standIn?: boolean;
  onClick: () => void;
}

function SuggestionSearchCard({
  item,
  selected,
  deselecting = false,
  expanded = false,
  mediaType,
  panelKind,
  growIn = false,
  standIn = false,
  onClick,
}: SuggestionSearchCardProps) {
  const searchTypeLabel = getSearchTypeLabel(item.searchType);
  const isPerson = searchTypeLabel === "Person";
  const showYear = !isPerson && !canHaveTvSeriesPanel(mediaType);
  const showYears = !isPerson && canHaveTvSeriesPanel(mediaType);

  return (
    <ExpandableCard
      testId="search-card"
      className={`result-card${standIn ? " stand-in" : ""}`}
      selected={selected}
      deselecting={deselecting}
      expanded={expanded}
      growIn={growIn}
      onClick={onClick}
    >
      {expanded ? (
        <>
          {panelKind === "movie" && (
            <PanelErrorBoundary what="movie" resetKey={item.itemID}>
              <MoviePanel itemId={item.itemID} />
            </PanelErrorBoundary>
          )}
          {panelKind === "tvseries" && (
            <PanelErrorBoundary what="TV series" resetKey={item.itemID}>
              <TvSeriesPanel itemId={item.itemID} />
            </PanelErrorBoundary>
          )}
          {panelKind === "person" && (
            <PanelErrorBoundary what="person" resetKey={item.itemID}>
              <PersonPanel itemId={item.itemID} />
            </PanelErrorBoundary>
          )}
        </>
      ) : standIn ? null : (
        <>
          {item.image ? (
            <img
              // 180 is the height it is shown at (see .card-image in App.css)
              {...getImdbImageSources(item.image, "height", 180)}
              alt={item.name}
              width={item.image.width}
              height={item.image.height}
              className="card-image"
            />
          ) : (
            <div className="card-image-placeholder">No image</div>
          )}
          <div className="card-details">
            <h2 className="card-name">{item.name}</h2>
            {/* Lines with nothing to show are left out */}
            {searchTypeLabel !== "—" && (
              <p>
                <strong>Search Type:</strong> {searchTypeLabel}
              </p>
            )}
            {!isPerson && mediaType != null && (
              <p>
                <strong>Media Type:</strong> {mediaType}
              </p>
            )}
            {item.rank != null && (
              <p>
                <strong>Rank:</strong> {item.rank}
              </p>
            )}
            {displayText(item.knownFor) !== "—" && (
              <p>
                <strong>Known For:</strong> {item.knownFor}
              </p>
            )}
            {showYear && item.year != null && (
              <p>
                <strong>Year:</strong> {item.year}
              </p>
            )}
            {showYears && displayText(item.years) !== "—" && (
              <p>
                <strong>Years:</strong> {item.years}
              </p>
            )}
          </div>
        </>
      )}
    </ExpandableCard>
  );
}

export default SuggestionSearchCard;
