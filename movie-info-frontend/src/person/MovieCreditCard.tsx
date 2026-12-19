import { type PanelCardProps } from "../shared/usePanelCards";
import CreditCard from "./CreditCard";
import {
  displayRoles,
  type PersonMovieCast,
  type PersonMovieCrew,
} from "./personTypes";

interface MovieCreditCardProps extends PanelCardProps {
  testId: string;
  // The person's credits in the movie (see groupByTitle), at least one
  credits: (PersonMovieCast | PersonMovieCrew)[];
}

// A person's cast or crew credits in a movie.
function MovieCreditCard({
  testId,
  credits,
  ...cardProps
}: MovieCreditCardProps) {
  const [credit] = credits;

  return (
    <CreditCard
      testId={testId}
      posterPath={credit.posterPath}
      title={credit.title}
      originalTitle={credit.originalTitle}
      role={displayRoles(credits)}
      date={credit.releaseDate}
      {...cardProps}
    />
  );
}

export default MovieCreditCard;
