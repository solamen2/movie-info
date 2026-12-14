import Collapsible from "../shared/Collapsible";
import type { OscarAward } from "./oscarTypes";
import { oscarCountLabel } from "./oscarUtils";
import OscarWinsAndNominations from "./OscarWinsAndNominations";

interface OscarsSectionProps {
  // The movie's or person's Academy Award wins and nominations: empty when
  // there are none, null only when the Oscars data could not be loaded
  oscars: OscarAward[] | null;
  // Whose they are, which decides what each line says: a movie's name the
  // category and the people honored, a person's the category, the year, and
  // the movie
  context: "movie" | "person";
}

// A movie's or person's "Oscars" section: the wins, then the nominations.
function OscarsSection({ oscars, context }: OscarsSectionProps) {
  return (
    <Collapsible
      title="Oscars"
      count={oscars?.length}
      countLabel={oscars ? oscarCountLabel(oscars) : undefined}
    >
      <OscarWinsAndNominations awards={oscars} context={context} />
    </Collapsible>
  );
}

export default OscarsSection;
