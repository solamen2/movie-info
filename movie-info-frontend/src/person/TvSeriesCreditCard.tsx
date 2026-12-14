import { type PanelCardProps } from "../shared/usePanelCards";
import CreditCard from "./CreditCard";
import {
  type PersonTvSeriesCast,
  type PersonTvSeriesCrew,
} from "./personTypes";

interface TvSeriesCreditCardProps extends PanelCardProps {
  testId: string;
  credit: PersonTvSeriesCast | PersonTvSeriesCrew;
}

// A person's cast or crew credit in a TV series.
function TvSeriesCreditCard({
  testId,
  credit,
  ...cardProps
}: TvSeriesCreditCardProps) {
  return (
    <CreditCard
      testId={testId}
      posterPath={credit.posterPath}
      title={credit.name}
      originalTitle={credit.originalName}
      role={"character" in credit ? credit.character : credit.job}
      date={credit.firstCreditAirDate ?? credit.firstAirDate}
      dateLabel={
        credit.firstCreditAirDate ? "First appearance" : "First air date"
      }
      episodeCount={credit.episodeCount}
      {...cardProps}
    />
  );
}

export default TvSeriesCreditCard;
