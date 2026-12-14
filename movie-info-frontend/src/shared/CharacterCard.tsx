import PersonCard from "./PersonCard";
import { type PanelCardProps } from "./usePanelCards";

interface CharacterCardProps extends PanelCardProps {
  // Someone credited with the one character they play: a movie's or a TV
  // episode's cast member, or an episode's guest star
  person: {
    name: string;
    originalName: string;
    profilePath: string | null;
    character: string;
  };
  testId?: string;
}

function CharacterCard({
  person,
  testId = "cast-card",
  ...cardProps
}: CharacterCardProps) {
  return (
    <PersonCard
      testId={testId}
      name={person.name}
      originalName={person.originalName}
      profilePath={person.profilePath}
      details={[person.character]}
      {...cardProps}
    />
  );
}

export default CharacterCard;
