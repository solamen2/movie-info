import { type ReactNode } from "react";

import OscarsSection from "../oscars/OscarsSection";
import AspectRatios from "../shared/AspectRatios";
import {
  aspectRatioGoogleSearchUrl,
  aspectRatiosLabel,
} from "../shared/aspectRatioUtils";
import CharacterCard from "../shared/CharacterCard";
import Collapsible from "../shared/Collapsible";
import DetailFacts, { type DetailFact } from "../shared/DetailFacts";
import DetailPanelStatus from "../shared/DetailPanelStatus";
import DetailPoster from "../shared/DetailPoster";
import FilterablePeopleList from "../shared/FilterablePeopleList";
import { homepageFact } from "../shared/homepageFact";
import ImdbLinkRow from "../shared/ImdbLinkRow";
import { knownForActorsFact, peopleFact } from "../shared/linkFacts";
import PlotSection from "../shared/PlotSection";
import TitleStatus from "../shared/TitleStatus";
import { useDetailData } from "../shared/useDetailData";
import { usePanelCards } from "../shared/usePanelCards";
import WatchProviderSection from "../shared/WatchProviderSection";
import WikipediaLinkRow from "../shared/WikipediaLinkRow";
import { usePageTitle } from "../utilities/pageTitle";
import {
  detailIdQuery,
  displayDate,
  displayGenres,
  displayMoney,
  displayRuntime,
  displayText,
} from "../utilities/utilities";
import InflationAdjustedMoney from "./InflationAdjustedMoney";
import { parseYearMonth } from "./inflationUtils";

import "../shared/shared.css";
import { imdbTitleUrl } from "./movieTypes";
import RtCriticsConsensus from "./RtCriticsConsensus";

interface MoviePanelProps {
  // The movie's IMDB or TMDB id (see isTmdbId)
  itemId: string;
}

// Shows a movie. Its cast cards open the person's own panel in place of this
// one (see usePanelCards).
function MoviePanel({ itemId }: MoviePanelProps) {
  const { data: movie, error } = useDetailData(
    `/api/movie?${detailIdQuery(itemId)}`,
    "movie",
  );
  const cards = usePanelCards({
    cardsIn: {
      cast: movie?.cast,
    },
  });

  usePageTitle(movie?.title, 1);

  if (error || !movie) {
    return <DetailPanelStatus error={error} what="movie" />;
  }

  const imdbUrl = imdbTitleUrl(movie.imdbId);
  const sortedCast = movie.cast.toSorted(
    (a, b) => a.billedOrder - b.billedOrder,
  );

  // A budget or revenue with its inflation adjustment, which needs the
  // release month and year; just the amount (or "—") without them. Keyed by
  // the movie so the adjustment's month and year start over with a new one.
  const releaseMonth = parseYearMonth(movie.releaseDate);
  const moneyFact = (amount: number, name: string): ReactNode =>
    amount <= 0 || releaseMonth === null ? (
      displayMoney(amount)
    ) : (
      <InflationAdjustedMoney
        key={movie.imdbId}
        amount={amount}
        releaseDate={releaseMonth}
        name={name}
      />
    );

  const facts: DetailFact[] = [
    ["Release Date", displayDate(movie.releaseDate)],
    ["Runtime", displayRuntime(movie.runtime)],
    peopleFact("Director", movie.directors),
    peopleFact("Writer", movie.writers),
    knownForActorsFact(
      movie.knownForActors,
      [{ cardType: "cast", people: movie.cast }],
      cards,
    ),
    ["Genres", displayGenres(movie.tmdbGenres, movie.omdbGenres)],
    ["Budget", moneyFact(movie.budget, "budget")],
    ["Revenue", moneyFact(movie.revenue, "revenue")],
    ["Rated", displayText(movie.rated)],
    [
      aspectRatiosLabel(movie.aspectRatios),
      <AspectRatios
        key="aspect-ratios"
        aspectRatios={movie.aspectRatios}
        searchUrl={aspectRatioGoogleSearchUrl(
          movie.title,
          movie.year === null ? "film" : `(${String(movie.year)} film)`,
        )}
      />,
    ],
    ["Origin Countries", displayText(movie.originCountries)],
    ["Production Countries", displayText(movie.productionCountries)],
    ["Origin Language", displayText(movie.originLanguage)],
    ["Spoken Languages", displayText(movie.spokenLanguages)],
    // Only when it differs from the title, which is the heading
    [
      "Original Title",
      movie.originalTitle === movie.title
        ? "—"
        : displayText(movie.originalTitle),
    ],
    ["Homepage", homepageFact(movie.homepage)],
  ];

  return (
    <div
      className={`detail-panel fly-origin${cards.hasSelection ? " has-child-selection" : ""}`}
      data-testid="movie-panel"
    >
      <div className="detail-panel-top">
        <DetailPoster image={movie.image} alt={movie.title} />
        <div className="detail-panel-heading">
          <div className="detail-title detail-title-row">
            <h2>{movie.title}</h2>
            <TitleStatus status={movie.status} usualStatus="Released" />
          </div>
          {movie.tagline && <p className="detail-tagline">{movie.tagline}</p>}
          <ImdbLinkRow
            url={imdbUrl}
            rating={movie.imdbRating}
            votes={movie.imdbVotes}
            rank={movie.imdbRank}
          />
          <WikipediaLinkRow url={movie.wikipediaLink} />
          <DetailFacts facts={facts} />
        </div>
      </div>

      <div className="detail-sections">
        <Collapsible
          title="Cast"
          count={movie.cast.length}
          {...cards.sectionProps("cast")}
        >
          <FilterablePeopleList
            label="cast"
            people={sortedCast}
            charactersOf={(c) => [c.character]}
            cardType="cast"
            cards={cards}
            renderCard={(c, cardProps) => (
              <CharacterCard key={c.id} person={c} {...cardProps} />
            )}
          />
        </Collapsible>
        <RtCriticsConsensus consensus={movie.rtCriticsConsensus} />
        <OscarsSection oscars={movie.oscars} context="movie" />
        <PlotSection
          title="Plot"
          sources={[
            { name: "TMDB", text: movie.tmdbPlot },
            { name: "OMDB", text: movie.omdbPlot },
            {
              name: "Wikipedia",
              text: movie.wikipediaPlot,
              error:
                movie.wikipediaPlot === null
                  ? "Wikipedia plot data from Wikipedia not available"
                  : undefined,
            },
          ]}
        />
        <WatchProviderSection
          flatrate={movie.watchProvidersFlatrate}
          rent={movie.watchProvidersRent}
          buy={movie.watchProvidersBuy}
        />
      </div>
    </div>
  );
}

export default MoviePanel;
