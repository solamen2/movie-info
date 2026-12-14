import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { type PersonTvSeriesCrew } from "./personTypes";
import TvSeriesCreditCard from "./TvSeriesCreditCard";

const credit: PersonTvSeriesCrew = {
  id: "c1",
  tmdbId: 90002,
  originalName: "Example Show",
  posterPath: null,
  firstAirDate: "1997-03-10",
  name: "Example Show",
  department: "Production",
  episodeCount: 22,
  firstCreditAirDate: "2001-10-02",
  job: "Executive Producer",
};

describe("TvSeriesCreditCard", () => {
  it("Should label the date of the person's first credit as their first appearance", () => {
    render(
      <TvSeriesCreditCard
        testId="tv-series-crew-card"
        credit={credit}
        selected={false}
        deselecting={false}
        highlighted={false}
        onClick={() => undefined}
      />,
    );
    expect(screen.getByTestId("tv-series-crew-card").textContent).toBe(
      "No imageExample ShowExecutive Producer22 episodesFirst appearance:Oct 2, 2001",
    );
  });

  it("Should label the date the series first aired as such when the credit has no date of its own", () => {
    render(
      <TvSeriesCreditCard
        testId="tv-series-crew-card"
        credit={{ ...credit, firstCreditAirDate: null }}
        selected={false}
        deselecting={false}
        highlighted={false}
        onClick={() => undefined}
      />,
    );
    expect(screen.getByTestId("tv-series-crew-card").textContent).toContain(
      "22 episodesFirst air date:Mar 10, 1997",
    );
  });
});
