import { type PanelCardProps } from "../shared/usePanelCards";
import CreditCard from "./CreditCard";
import { type PersonMovieCast, type PersonMovieCrew } from "./personTypes";

interface MovieCreditCardProps extends PanelCardProps {
  testId: string;
  credit: PersonMovieCast | PersonMovieCrew;
}

// A person's cast or crew credit in a movie.
function MovieCreditCard({
  testId,
  credit,
  ...cardProps
}: MovieCreditCardProps) {
  return (
    <CreditCard
      testId={testId}
      posterPath={credit.posterPath}
      title={credit.title}
      originalTitle={credit.originalTitle}
      role={"character" in credit ? credit.character : credit.job}
      date={credit.releaseDate}
      {...cardProps}
    />
  );
}

export default MovieCreditCard;
