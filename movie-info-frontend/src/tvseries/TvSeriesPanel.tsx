import { useLocation, useNavigate, useSearchParams } from "react-router-dom";

import { imdbTitleUrl } from "../movie/movieTypes";
import AspectRatios from "../shared/AspectRatios";
import {
  aspectRatioGoogleSearchUrl,
  aspectRatiosLabel,
} from "../shared/aspectRatioUtils";
import Collapsible from "../shared/Collapsible";
import DetailFacts, { type DetailFact } from "../shared/DetailFacts";
import DetailPanelStatus from "../shared/DetailPanelStatus";
import DetailPoster from "../shared/DetailPoster";
import { homepageFact } from "../shared/homepageFact";
import HorizontalList from "../shared/HorizontalList";
import ImdbLinkRow from "../shared/ImdbLinkRow";
import { knownForActorsFact, peopleFact } from "../shared/linkFacts";
import PlotSection from "../shared/PlotSection";
import { separatedValues } from "../shared/separatedValues";
import TitleStatus from "../shared/TitleStatus";
import {
  selectionCardProps,
  useCardSelection,
} from "../shared/useCardSelection";
import { useDetailData } from "../shared/useDetailData";
import { usePanelCards } from "../shared/usePanelCards";
import WatchProviderSection from "../shared/WatchProviderSection";
import WikipediaLinkRow from "../shared/WikipediaLinkRow";
import { usePageTitle } from "../utilities/pageTitle";
import {
  detailIdQuery,
  displayDate,
  displayGenres,
  displayRuntime,
  displayText,
  getIntParam,
  withQueryParams,
} from "../utilities/utilities";
import NetworkCard from "./NetworkCard";
import SeasonCard from "./SeasonCard";

import "../shared/shared.css";
import "./tvseries.css";
import TvSeriesCastCollapsible, {
  TV_SERIES_CAST_CARD_TYPE,
} from "./TvSeriesCastCollapsible";
import { sortSeasons } from "./tvSeriesTypes";

// TMDB lists every distinct episode runtime a series has had
function displayEpisodeRunTimes(minutes: number[]): string {
  const runtimes = minutes.filter((m) => m > 0).map(displayRuntime);
  return runtimes.length > 0 ? runtimes.join(", ") : "—";
}

interface TvSeriesPanelProps {
  // The TV series' IMDB or TMDB id (see isTmdbId)
  itemId: string;
}

// Shows a TV series. A season within it is selected via the URL's
// `?tmdbTvSeriesId=…&seasonNumber=…` query parameters (the same ones the
// /api/tvseason call takes), so browser back / forward and directly loaded
// URLs work for seasons too. Its cast cards open the person's own panel in
// place of this one (see usePanelCards).
function TvSeriesPanel({ itemId }: TvSeriesPanelProps) {
  const { data: tvSeries, error } = useDetailData(
    `/api/tvseries?${detailIdQuery(itemId)}`,
    "TV series",
  );
  const [searchParams] = useSearchParams();
  const location = useLocation();
  const navigate = useNavigate();
  const selectedSeasonNumber = getIntParam(searchParams, "seasonNumber");
  const tmdbTvSeriesIdParam = getIntParam(searchParams, "tmdbTvSeriesId");
  const seasonSelection = useCardSelection({
    targetId:
      selectedSeasonNumber === null ? null : String(selectedSeasonNumber),
    opensPanel: true,
    hasCardFor: (id) =>
      tvSeries?.seasons.some((s) => String(s.seasonNumber) === id) ?? false,
  });
  const cards = usePanelCards({
    cardsIn: {
      [TV_SERIES_CAST_CARD_TYPE]: tvSeries?.cast,
    },
    // With a season open, the URL's card is one of the season's / episode's
    enabled: selectedSeasonNumber === null,
  });

  usePageTitle(tvSeries?.name, 1);

  if (error || !tvSeries) {
    return <DetailPanelStatus error={error} what="TV series" />;
  }

  const imdbUrl = imdbTitleUrl(tvSeries.imdbId);
  const tmdbTvSeriesId = tmdbTvSeriesIdParam ?? tvSeries.tmdbId;
  const sortedSeasons = sortSeasons(tvSeries.seasons);
  // TMDB lists a series' specials as a season of their own, numbered 0, which
  // "Number of Seasons" above does not count; the section's count says the
  // same number, and that there are specials besides.
  const numberedSeasonCount = tvSeries.seasons.filter(
    (s) => s.seasonNumber > 0,
  ).length;
  const hasSpecials = numberedSeasonCount < tvSeries.seasons.length;
  const seasonSelected = seasonSelection.selectedId !== null;

  const facts: DetailFact[] = [
    ["Years", displayText(tvSeries.years)],
    ["First Air Date", displayDate(tvSeries.firstAirDate)],
    ["Last Air Date", displayDate(tvSeries.lastAirDate)],
    ["Next Air Date", displayDate(tvSeries.nextAirDate)],
    ["Number of Seasons", displayText(tvSeries.numberOfSeasons)],
    ["Number of Episodes", displayText(tvSeries.numberOfEpisodes)],
    peopleFact("Creator", tvSeries.creators),
    knownForActorsFact(
      tvSeries.knownForActors,
      [{ cardType: TV_SERIES_CAST_CARD_TYPE, people: tvSeries.cast }],
      cards,
    ),
    ["Type", displayText(tvSeries.tvSeriesType)],
    ["Genres", displayGenres(tvSeries.tmdbGenres, tvSeries.omdbGenres)],
    [
      "Average Runtime",
      separatedValues([
        displayRuntime(tvSeries.omdbAverageEpisodeRuntimeNumber),
        displayEpisodeRunTimes(tvSeries.tmdbEpisodeRunTimes),
      ]),
    ],
    ["Rated", displayText(tvSeries.rated)],
    [
      aspectRatiosLabel(tvSeries.aspectRatios),
      <AspectRatios
        key="aspect-ratios"
        aspectRatios={tvSeries.aspectRatios}
        searchUrl={aspectRatioGoogleSearchUrl(tvSeries.name, "TV series")}
      />,
    ],
    // Only when it differs from the name, which is the heading
    [
      "Original Name",
      tvSeries.originalName === tvSeries.name
        ? "—"
        : displayText(tvSeries.originalName),
    ],
    ["Origin Countries", displayText(tvSeries.originCountries)],
    ["Production Countries", displayText(tvSeries.productionCountries)],
    ["Origin Language", displayText(tvSeries.originLanguage)],
    ["Spoken Languages", displayText(tvSeries.spokenLanguages)],
    ["Homepage", homepageFact(tvSeries.homepage)],
  ];

  return (
    <div
      className={`detail-panel fly-origin${seasonSelected || cards.hasSelection ? " has-child-selection" : ""}`}
      data-testid="tv-series-panel"
    >
      <div className="detail-panel-top">
        <DetailPoster image={tvSeries.image} alt={tvSeries.name} />
        <div className="detail-panel-heading">
          <div className="detail-title detail-title-row">
            <h2>{tvSeries.name}</h2>
            <TitleStatus status={tvSeries.status} usualStatus="Ended" />
          </div>
          {tvSeries.tagline && (
            <p className="detail-tagline">{tvSeries.tagline}</p>
          )}
          <ImdbLinkRow
            url={imdbUrl}
            rating={tvSeries.imdbRating}
            votes={tvSeries.imdbVotes}
            rank={tvSeries.imdbRank}
          />
          <WikipediaLinkRow url={tvSeries.wikipediaLink} />
          <DetailFacts facts={facts} />
        </div>
      </div>

      <div className="detail-sections">
        <Collapsible
          title="Seasons"
          count={tvSeries.seasons.length}
          countLabel={
            hasSpecials
              ? numberedSeasonCount > 0
                ? `${String(numberedSeasonCount)} + specials`
                : "specials"
              : undefined
          }
          forceOpen={seasonSelected}
          childSelected={seasonSelected}
        >
          <HorizontalList hasSelection={seasonSelected}>
            {sortedSeasons.map((s) => {
              const seasonId = String(s.seasonNumber);
              return (
                <SeasonCard
                  key={s.id}
                  season={s}
                  tmdbTvSeriesId={tmdbTvSeriesId}
                  tvSeriesImdbId={tvSeries.imdbId}
                  tvSeriesName={tvSeries.name}
                  {...selectionCardProps(seasonSelection, seasonId)}
                  onExpand={() => {
                    void navigate(
                      withQueryParams(location.pathname, location.search, {
                        tmdbTvSeriesId: String(tvSeries.tmdbId),
                        seasonNumber: seasonId,
                        episodeNumber: null,
                      }),
                    );
                  }}
                />
              );
            })}
          </HorizontalList>
        </Collapsible>
        <TvSeriesCastCollapsible cast={tvSeries.cast} cards={cards} />
        <PlotSection
          title="Overview"
          sources={[
            { name: "TMDB", text: tvSeries.tmdbOverview },
            { name: "OMDB", text: tvSeries.omdbOverview },
          ]}
        />
        <Collapsible title="Networks" count={tvSeries.networks.length}>
          <HorizontalList label="Networks">
            {tvSeries.networks.map((n) => (
              <NetworkCard key={n.id} network={n} />
            ))}
          </HorizontalList>
        </Collapsible>
        <WatchProviderSection
          flatrate={tvSeries.watchProvidersFlatrate}
          rent={tvSeries.watchProvidersRent}
          buy={tvSeries.watchProvidersBuy}
        />
      </div>
    </div>
  );
}

export default TvSeriesPanel;
