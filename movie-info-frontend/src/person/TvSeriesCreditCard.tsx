import { type PanelCardProps } from "../shared/usePanelCards";
import CreditCard from "./CreditCard";
import {
  displayRoles,
  firstCreditAirDate,
  type PersonTvSeriesCast,
  type PersonTvSeriesCrew,
} from "./personTypes";

interface TvSeriesCreditCardProps extends PanelCardProps {
  testId: string;
  // The person's credits in the TV series (see groupByTitle), at least one
  credits: (PersonTvSeriesCast | PersonTvSeriesCrew)[];
}

// A person's cast or crew credits in a TV series.
function TvSeriesCreditCard({
  testId,
  credits,
  ...cardProps
}: TvSeriesCreditCardProps) {
  const [credit] = credits;
  const firstCreditDate = firstCreditAirDate(credits);
  // The same episodes may count towards several of the credits (written and
  // directed, say), so the numbers can't be added up: the highest of them is
  // the least it can be in all.
  const episodeCount = Math.max(...credits.map((c) => c.episodeCount ?? 0));

  return (
    <CreditCard
      testId={testId}
      posterPath={credit.posterPath}
      title={credit.name}
      originalTitle={credit.originalName}
      role={displayRoles(credits)}
      date={firstCreditDate ?? credit.firstAirDate}
      dateLabel={firstCreditDate ? "First appearance" : "First air date"}
      episodeCount={episodeCount}
      {...cardProps}
    />
  );
}

export default TvSeriesCreditCard;
