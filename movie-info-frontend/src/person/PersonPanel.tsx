import { useState } from "react";

import OscarsSection from "../oscars/OscarsSection";
import Collapsible from "../shared/Collapsible";
import DetailFacts, { type DetailFact } from "../shared/DetailFacts";
import DetailPanelStatus from "../shared/DetailPanelStatus";
import DetailPoster from "../shared/DetailPoster";
import { homepageFact } from "../shared/homepageFact";
import HorizontalList from "../shared/HorizontalList";
import ImdbLinkRow from "../shared/ImdbLinkRow";
import { knownForCreditFact } from "../shared/linkFacts";
import OptionToggle from "../shared/OptionToggle";
import type { TmdbGender } from "../shared/sharedTypes";
import { useDetailData } from "../shared/useDetailData";
import { type PanelCardProps, usePanelCards } from "../shared/usePanelCards";
import WikipediaLinkRow from "../shared/WikipediaLinkRow";
import { usePageTitle } from "../utilities/pageTitle";
import {
  detailIdQuery,
  displayAge,
  displayDate,
  displayText,
  getAge,
} from "../utilities/utilities";
import {
  crewFilterLabel,
  matchesCrewFilter,
  MOVIE_CREW_FILTERS,
  NO_CREW_FILTER,
  TV_SERIES_CREW_FILTERS,
} from "./crewFilters";
import MovieCreditCard from "./MovieCreditCard";
import {
  firstCreditAirDate,
  groupByTitle,
  imdbNameUrl,
  sortByDateDescending,
} from "./personTypes";
import ProfileImagesList from "./ProfileImagesList";

import "../shared/shared.css";
import "./person.css";
import TvSeriesCreditCard from "./TvSeriesCreditCard";

const GENDER_LABELS: Record<TmdbGender, string> = {
  NotSetNotSpecified: "Not specified",
  Female: "Female",
  Male: "Male",
  NonBinary: "Non-binary",
};

// Whether a title's crew credits card is shown under the section's filter. The
// URL's own card is shown whatever the filter says, so a card opened from
// elsewhere in the panel (see DetailLink) is always there to be flown and
// highlighted.
function isShown(
  filter: string,
  credits: { department: string; job: string }[],
  cardProps: PanelCardProps,
): boolean {
  return (
    cardProps.selected ||
    cardProps.deselecting ||
    cardProps.highlighted ||
    matchesCrewFilter(filter, credits)
  );
}

interface PersonPanelProps {
  // The person's IMDB or TMDB id (see isTmdbId)
  itemId: string;
}

// Shows a person. Each movie and TV series they are credited in has one card
// per credits section, whatever the number of their credits in it (see
// groupByTitle). The cards open the movie's /
// TV series' own panel in place of this one (see usePanelCards). Each crew
// credits section can be narrowed down to one role (see crewFilters); the
// choice lasts as long as the panel stays mounted and is not part of the URL.
function PersonPanel({ itemId }: PersonPanelProps) {
  const { data: person, error } = useDetailData(
    `/api/person?${detailIdQuery(itemId)}`,
    "person",
  );
  const cards = usePanelCards({
    cardsIn: {
      "movie-cast-credits": person?.movieCastCredits,
      "movie-crew-credits": person?.movieCrewCredits,
      "tv-series-cast-credits": person?.tvSeriesCastCredits,
      "tv-series-crew-credits": person?.tvSeriesCrewCredits,
    },
  });
  const [movieCrewFilter, setMovieCrewFilter] = useState(NO_CREW_FILTER);
  const [tvSeriesCrewFilter, setTvSeriesCrewFilter] = useState(NO_CREW_FILTER);

  usePageTitle(person?.name, 1);

  if (error || !person) {
    return <DetailPanelStatus error={error} what="person" />;
  }

  const movieCastCredits = sortByDateDescending(
    groupByTitle(person.movieCastCredits),
    ([c]) => c.releaseDate,
  );
  const movieCrewCredits = sortByDateDescending(
    groupByTitle(person.movieCrewCredits),
    ([c]) => c.releaseDate,
  );
  const tvSeriesCastCredits = sortByDateDescending(
    groupByTitle(person.tvSeriesCastCredits),
    (credits) => firstCreditAirDate(credits) ?? credits[0].firstAirDate,
  );
  const tvSeriesCrewCredits = sortByDateDescending(
    groupByTitle(person.tvSeriesCrewCredits),
    (credits) => firstCreditAirDate(credits) ?? credits[0].firstAirDate,
  );
  const movieCastSelected = cards.isSelectedIn("movie-cast-credits");
  const movieCrewSelected = cards.isSelectedIn("movie-crew-credits");
  const tvSeriesCastSelected = cards.isSelectedIn("tv-series-cast-credits");
  const tvSeriesCrewSelected = cards.isSelectedIn("tv-series-crew-credits");

  const age = getAge(person.birthday, person.deathday);

  const facts: DetailFact[] = [
    knownForCreditFact(
      person.knownForMovies,
      [
        ...movieCastCredits.map(([c]) => ({
          cardType: "movie-cast-credits",
          panelKind: "movie" as const,
          tmdbId: c.tmdbId,
          title: c.title,
          date: c.releaseDate,
        })),
        ...movieCrewCredits.map(([c]) => ({
          cardType: "movie-crew-credits",
          panelKind: "movie" as const,
          tmdbId: c.tmdbId,
          title: c.title,
          date: c.releaseDate,
        })),
        ...tvSeriesCastCredits.map(([c]) => ({
          cardType: "tv-series-cast-credits",
          panelKind: "tvseries" as const,
          tmdbId: c.tmdbId,
          title: c.name,
          date: c.firstAirDate,
        })),
        ...tvSeriesCrewCredits.map(([c]) => ({
          cardType: "tv-series-crew-credits",
          panelKind: "tvseries" as const,
          tmdbId: c.tmdbId,
          title: c.name,
          date: c.firstAirDate,
        })),
      ],
      cards,
    ),
    ["Known For Department", displayText(person.knownForDepartment)],
    [
      "Birthday",
      displayDate(person.birthday) === "—" ? (
        "—"
      ) : (
        <>
          {displayDate(person.birthday)}
          {age !== null && (
            <>
              {" "}
              <i data-testid="person-age">{displayAge(age)}</i>
            </>
          )}
        </>
      ),
    ],
    ["Deathday", displayDate(person.deathday)],
    ["Place of Birth", displayText(person.placeOfBirth)],
    ["Gender", GENDER_LABELS[person.gender]],
    ["Also Known As", displayText(person.alsoKnownAs.join(", "))],
    ["Homepage", homepageFact(person.homepage)],
  ];

  return (
    <div
      className={`detail-panel fly-origin${cards.hasSelection ? " has-child-selection" : ""}`}
      data-testid="person-panel"
    >
      <div className="detail-panel-top">
        <DetailPoster image={person.image} alt={person.name} />
        <div className="detail-panel-heading">
          <h2 className="detail-title">{person.name}</h2>
          <ImdbLinkRow
            url={imdbNameUrl(person.imdbId)}
            rank={person.imdbRank}
          />
          <WikipediaLinkRow url={person.wikipediaLink} />
          <DetailFacts facts={facts} />
        </div>
      </div>

      <div className="detail-sections">
        {displayText(person.biography) !== "—" && (
          <Collapsible title="Biography">
            <p className="detail-prose person-biography">{person.biography}</p>
          </Collapsible>
        )}
        <OscarsSection oscars={person.oscars} context="person" />
        <Collapsible
          title="Movie Cast Credits"
          count={movieCastCredits.length}
          {...cards.sectionProps("movie-cast-credits")}
        >
          <HorizontalList hasSelection={movieCastSelected}>
            {movieCastCredits.map((credits) => (
              <MovieCreditCard
                key={credits[0].id}
                testId="movie-cast-card"
                credits={credits}
                {...cards.cardProps(
                  "movie-cast-credits",
                  "movie",
                  credits[0].tmdbId,
                )}
              />
            ))}
          </HorizontalList>
        </Collapsible>
        <Collapsible
          title="Movie Crew Credits"
          count={movieCrewCredits.length}
          {...cards.sectionProps("movie-crew-credits")}
        >
          <OptionToggle
            label="Movie crew credits filter"
            options={MOVIE_CREW_FILTERS}
            labelOf={(filter) => crewFilterLabel(filter, movieCrewCredits)}
            selected={movieCrewFilter}
            onSelect={setMovieCrewFilter}
          />
          <HorizontalList hasSelection={movieCrewSelected}>
            {movieCrewCredits.flatMap((credits) => {
              const cardProps = cards.cardProps(
                "movie-crew-credits",
                "movie",
                credits[0].tmdbId,
              );
              return isShown(movieCrewFilter, credits, cardProps)
                ? [
                    <MovieCreditCard
                      key={credits[0].id}
                      testId="movie-crew-card"
                      credits={credits}
                      {...cardProps}
                    />,
                  ]
                : [];
            })}
          </HorizontalList>
        </Collapsible>
        <Collapsible
          title="TV Series Cast Credits"
          count={tvSeriesCastCredits.length}
          {...cards.sectionProps("tv-series-cast-credits")}
        >
          <HorizontalList hasSelection={tvSeriesCastSelected}>
            {tvSeriesCastCredits.map((credits) => (
              <TvSeriesCreditCard
                key={credits[0].id}
                testId="tv-series-cast-card"
                credits={credits}
                {...cards.cardProps(
                  "tv-series-cast-credits",
                  "tvseries",
                  credits[0].tmdbId,
                )}
              />
            ))}
          </HorizontalList>
        </Collapsible>
        <Collapsible
          title="TV Series Crew Credits"
          count={tvSeriesCrewCredits.length}
          {...cards.sectionProps("tv-series-crew-credits")}
        >
          <OptionToggle
            label="TV series crew credits filter"
            options={TV_SERIES_CREW_FILTERS}
            labelOf={(filter) => crewFilterLabel(filter, tvSeriesCrewCredits)}
            selected={tvSeriesCrewFilter}
            onSelect={setTvSeriesCrewFilter}
          />
          <HorizontalList hasSelection={tvSeriesCrewSelected}>
            {tvSeriesCrewCredits.flatMap((credits) => {
              const cardProps = cards.cardProps(
                "tv-series-crew-credits",
                "tvseries",
                credits[0].tmdbId,
              );
              return isShown(tvSeriesCrewFilter, credits, cardProps)
                ? [
                    <TvSeriesCreditCard
                      key={credits[0].id}
                      testId="tv-series-crew-card"
                      credits={credits}
                      {...cardProps}
                    />,
                  ]
                : [];
            })}
          </HorizontalList>
        </Collapsible>
        <Collapsible title="Profile Images" count={person.profileImages.length}>
          <ProfileImagesList name={person.name} images={person.profileImages} />
        </Collapsible>
      </div>
    </div>
  );
}

export default PersonPanel;
