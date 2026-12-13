import { getTmdbImageUrl } from "../utilities/utilities";
import DeferredImage from "./DeferredImage";
import ExpandableCard from "./ExpandableCard";
import { type PanelCardProps } from "./usePanelCards";

import "./shared.css";

interface PersonCardProps extends PanelCardProps {
  testId: string;
  name: string;
  originalName: string;
  profilePath: string | null;
  // Secondary lines shown under the name (character, job, episode count, ...);
  // empty ones are skipped.
  details: string[];
}

// Shared layout for the cast / crew / creator / guest star cards shown in the
// horizontally scrolling rows of the movie, TV series and TV episode panels.
// The card can be selected (highlighted and flown to its panel's corner) on
// the way to the person's own panel, or highlighted in its place; see
// usePanelCards.
function PersonCard({
  testId,
  name,
  originalName,
  profilePath,
  details,
  selected,
  deselecting,
  highlighted,
  onClick,
}: PersonCardProps) {
  const imageUrl = getTmdbImageUrl(profilePath, "w185");

  return (
    <ExpandableCard
      className="person-card"
      testId={testId}
      selected={selected}
      deselecting={deselecting}
      highlighted={highlighted}
      expanded={false}
      onClick={onClick}
    >
      {imageUrl ? (
        <DeferredImage
          src={imageUrl}
          alt={name}
          className="person-card-image"
          placeholderClassName="person-card-image-placeholder"
        />
      ) : (
        <div className="person-card-image person-card-image-placeholder">
          No image
        </div>
      )}
      <p className="person-card-name">{name}</p>
      {originalName && originalName !== name && (
        <p className="person-card-secondary">({originalName})</p>
      )}
      {details
        .filter((detail) => detail !== "")
        .map((detail, i) => (
          // oxlint-disable-next-line react/no-array-index-key -- details are plain lines of text, which may repeat
          <p className="person-card-secondary" key={i}>
            {detail}
          </p>
        ))}
    </ExpandableCard>
  );
}

export default PersonCard;
