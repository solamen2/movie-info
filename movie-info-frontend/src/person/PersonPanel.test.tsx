import {
  act,
  fireEvent,
  render,
  screen,
  waitFor,
  within,
} from "@testing-library/react";
import { http, HttpResponse } from "msw";
import { MemoryRouter } from "react-router-dom";
import { afterEach, describe, expect, it, vi } from "vitest";

import personDataJson1 from "../../tests/mocks/data/personData1.json" with { type: "json" };
import { server } from "../../tests/mocks/node.ts";
import {
  type AppRouter,
  renderApp,
  submitSearch,
  findPanelCard,
} from "../../tests/renderApp";
import { CARD_FLY_MS } from "../shared/useCardSelection";
import PersonPanel from "./PersonPanel";

async function searchAndSelectExamplePerson() {
  const utils = renderApp();
  submitSearch("1");

  const personText = await screen.findByText("Example Smith");
  const personCard = personText.closest<HTMLDivElement>(
    '[data-testid="search-card"]',
  );
  if (!personCard) {
    throw new Error("Person search card not found");
  }
  fireEvent.click(personCard);
  return { ...utils, personCard };
}

const tvSeriesCrew = (
  tmdbId: number,
  name: string,
  department: string,
  job: string,
) => ({
  id: `tw${String(tmdbId)}`,
  tmdbId,
  originalName: name,
  posterPath: null,
  firstAirDate: "2001-01-01",
  name,
  department,
  episodeCount: 1,
  firstCreditAirDate: null,
  job,
});

async function renderPersonWithCrewCredits() {
  const [movieCredit] = personDataJson1.movieCrewCredits;
  const movieCrew = (
    tmdbId: number,
    title: string,
    department: string,
    job: string,
  ) => ({
    ...movieCredit,
    id: `mw${String(tmdbId)}`,
    tmdbId,
    title,
    originalTitle: title,
    department,
    job,
  });
  server.use(
    http.get("/api/person", () =>
      HttpResponse.json({
        ...personDataJson1,
        movieCrewCredits: [
          movieCredit,
          movieCrew(82002, "Directed Film", "Directing", "Director"),
          movieCrew(82003, "Assisted Film", "Directing", "Assistant Director"),
          movieCrew(82004, "Written Film", "Writing", "Screenplay"),
          movieCrew(82005, "Novel Film", "Writing", "Novel"),
        ],
        tvSeriesCrewCredits: [
          tvSeriesCrew(83101, "Directed Show", "Directing", "Director"),
          tvSeriesCrew(83102, "Written Show", "Writing", "Writer"),
          tvSeriesCrew(83103, "Created Show", "Creator", "Creator"),
          tvSeriesCrew(83104, "Produced Show", "Production", "Producer"),
        ],
      }),
    ),
  );
  render(
    <MemoryRouter>
      <PersonPanel itemId="nm9000000" />
    </MemoryRouter>,
  );
  return await screen.findByTestId("person-panel");
}

function cardTitles(testId: string) {
  return screen
    .queryAllByTestId(testId)
    .map((c) => c.querySelector(".credit-card-name")?.textContent ?? "")
    .toSorted((a, b) => a.localeCompare(b));
}

function filterGroup(sectionTitle: string) {
  const body = screen.getByText(sectionTitle).closest("details")?.lastChild;
  const group = body?.firstChild;
  if (!(group instanceof HTMLElement)) {
    throw new Error(`${sectionTitle} filter not found`);
  }
  expect(group).toHaveAttribute("role", "group");
  return within(group);
}

async function renderPersonWithRepeatedCredits() {
  const [movieCast] = personDataJson1.movieCastCredits;
  const [movieCrew] = personDataJson1.movieCrewCredits;
  const [tvSeriesCast] = personDataJson1.tvSeriesCastCredits;
  const crewOf = (id: string, department: string, job: string) => ({
    ...movieCrew,
    id,
    department,
    job,
  });
  const otherFilm = {
    tmdbId: 82009,
    title: "Other Film",
    originalTitle: "Other Film",
  };
  server.use(
    http.get("/api/person", () =>
      HttpResponse.json({
        ...personDataJson1,
        movieCastCredits: [
          movieCast,
          { ...movieCast, id: "mc9", character: "Example Twin" },
          { ...movieCast, id: "mc10", character: "Example Sidekick" },
        ],
        movieCrewCredits: [
          crewOf("mw1", "Writing", "Screenplay"),
          crewOf("mw2", "Production", "Producer"),
          { ...crewOf("mw3", "Production", "Producer"), ...otherFilm },
          crewOf("mw4", "Directing", "Director"),
          crewOf("mw5", "Writing", "Story"),
        ],
        tvSeriesCastCredits: [
          tvSeriesCast,
          {
            ...tvSeriesCast,
            id: "tc9",
            character: "Example Vampire",
            episodeCount: 2,
          },
        ],
      }),
    ),
  );
  render(
    <MemoryRouter>
      <PersonPanel itemId="nm9000000" />
    </MemoryRouter>,
  );
  return await screen.findByTestId("person-panel");
}

describe("PersonPanel", () => {
  afterEach(() => {
    vi.restoreAllMocks();
    vi.useRealTimers();
  });

  describe("When a person search card is selected", () => {
    it("Should expand the card into the person panel after the fly animation", async () => {
      const { personCard } = await searchAndSelectExamplePerson();

      expect(personCard.classList.contains("selected")).toBe(true);
      expect(personCard.classList.contains("expanded")).toBe(false);

      const panel = await screen.findByTestId("person-panel");
      expect(personCard.classList.contains("expanded")).toBe(true);
      expect(personCard).toContainElement(panel);
      expect(screen.queryByTestId("movie-panel")).not.toBeInTheDocument();
    });

    it("Should render the name to the right of the profile image at the top of the panel", async () => {
      await searchAndSelectExamplePerson();
      const panel = await screen.findByTestId("person-panel");

      const top = panel.querySelector(".detail-panel-top");
      const image = screen.getByAltText("Example Smith");
      const heading = screen.getByRole("heading", { name: "Example Smith" });
      expect(image).toHaveAttribute("src", "https://example.com/example1.jpg");
      expect(top?.firstElementChild).toBe(image);
      expect(image.nextElementSibling).toContainElement(heading);
    });

    it("Should render the visible person data members", async () => {
      vi.useFakeTimers({ toFake: ["Date"], now: new Date(2026, 8, 28) });
      await searchAndSelectExamplePerson();
      const panel = await screen.findByTestId("person-panel");
      const text = panel.textContent;
      expect(screen.getByTestId("person-age").tagName).toBe("I");

      for (const expected of [
        "Example SmithIMDB:LinkCopyRank: 3Wikipedia:LinkCopy",
        "Known ForActress, Example Film",
        "Known For DepartmentActing",
        "Also Known AsExample Smithee, Betsy Smith",
        "BirthdayApr 14, 1977 (49)Place of Birth",
        "Place of BirthNew York City, New York, USA",
        "GenderFemale",
        "Homepagehttps://example.com/example-smith",
      ]) {
        expect(text).toContain(expected);
      }
    });

    it("Should not render the hidden person data members", async () => {
      await searchAndSelectExamplePerson();
      const panel = await screen.findByTestId("person-panel");
      const text = panel.textContent;

      for (const hidden of [
        "nm9000000",
        "Imdb Id",
        "/exampleSmithProfile.jpg",
      ]) {
        expect(text).not.toContain(hidden);
      }
    });

    it("Should order the collapsed sections with the biography first and profile images last", async () => {
      await searchAndSelectExamplePerson();
      const panel = await screen.findByTestId("person-panel");

      const summaries = [...panel.querySelectorAll("summary")].map(
        (s) => s.textContent,
      );
      expect(summaries).toEqual([
        "Biography",
        "Oscars(2 wins, 2 noms)",
        "Movie Cast Credits(3)",
        "Movie Crew Credits(1)",
        "TV Series Cast Credits(2)",
        "Profile Images(2)",
      ]);
    });

    it("Should hide the biography, credits, and profile images behind collapsed sections", async () => {
      await searchAndSelectExamplePerson();
      await screen.findByTestId("person-panel");

      for (const [summary, content] of [
        ["Biography", "She is especially known for Example Film."],
        ["Oscars", "Example Film as Example Hero"],
        ["Movie Cast Credits", "Example Hero"],
        ["Movie Crew Credits", "Example Produced Film"],
        ["TV Series Cast Credits", "Example Slayer"],
      ]) {
        const details = screen
          .getByText(summary, { selector: "summary" })
          .closest("details");
        if (!details) {
          throw new Error(`Collapsible for ${summary} not found`);
        }
        expect(details.open).toBe(false);
        expect(details.textContent).toContain(content);
      }

      const profileImagesDetails = screen
        .getByText("Profile Images")
        .closest("details");
      expect(profileImagesDetails?.open).toBe(false);
      expect(profileImagesDetails).toContainElement(
        screen.getByTestId("profile-images-list"),
      );
    });

    it("Should list the person's Oscar wins, then their nominations, with the year and movie", async () => {
      await searchAndSelectExamplePerson();
      const panel = await screen.findByTestId("person-panel");
      const oscars = within(panel).getByText("Oscars").closest("details");
      if (!oscars) {
        throw new Error("Oscars section not found");
      }

      const wins = within(oscars).getByTestId("oscar-Wins");
      expect(
        [...wins.querySelectorAll("li")].map((li) => li.textContent),
      ).toEqual([
        "Best Picture (2016): Example Movie — Example Producer and Example Smith, Producers",
        "Best Actress* (2016): Example Film as Example Hero",
      ]);
      const nominations = within(oscars).getByTestId("oscar-Nominations");
      expect(
        [...nominations.querySelectorAll("li")].map((li) => li.textContent),
      ).toEqual([
        // Their own name goes without saying, for directing as for acting
        "Best Director (2016): Example Movie",
        "Best Supporting Actress (2010): Example Old Film as Example Sidekick",
      ]);
      // The movies link to their panels, keeping the search query
      expect(
        within(wins).getByRole("link", { name: "Example Film" }),
      ).toHaveAttribute("href", "/movie/tt0000002?q=1");
    });

    it("Should render movie credits as cards in horizontal lists, newest first with undated credits last", async () => {
      await searchAndSelectExamplePerson();
      await screen.findByTestId("person-panel");

      const movieCastCards = screen.getAllByTestId("movie-cast-card");
      expect(movieCastCards.map((c) => c.textContent)).toEqual([
        "No imageExample Film(Film d'exemple)Example HeroNov 10, 2006",
        "Example Old FilmExample SidekickMar 5, 1999",
        "No imageExample Upcoming Film",
      ]);
      expect(screen.getByAltText("Example Old Film")).toHaveAttribute(
        "src",
        "https://image.tmdb.org/t/p/w185/exampleOldFilm.jpg",
      );

      const movieCrewCards = screen.getAllByTestId("movie-crew-card");
      expect(movieCrewCards.map((c) => c.textContent)).toEqual([
        // One card for both of the person's jobs on the film
        "Example Produced FilmCo-Producer, Executive ProducerAug 27, 2004",
      ]);

      for (const card of [...movieCastCards, ...movieCrewCards]) {
        expect(card.parentElement?.classList.contains("horizontal-list")).toBe(
          true,
        );
      }
    });

    it("Should render TV series credits as cards in horizontal lists, newest credit first", async () => {
      await searchAndSelectExamplePerson();
      await screen.findByTestId("person-panel");

      const tvSeriesCastCards = screen.getAllByTestId("tv-series-cast-card");
      expect(tvSeriesCastCards.map((c) => c.textContent)).toEqual([
        "No imageExample Talk ShowSelf1 episodeFirst appearance:Sep 13, 2011",
        "Example ShowExample Slayer144 episodesFirst appearance:Mar 10, 1997",
      ]);
      for (const card of tvSeriesCastCards) {
        expect(card.parentElement?.classList.contains("horizontal-list")).toBe(
          true,
        );
      }
      expect(screen.queryAllByTestId("tv-series-crew-card")).toHaveLength(0);
    });

    it("Should render the profile images in a vertical list", async () => {
      await searchAndSelectExamplePerson();
      await screen.findByTestId("person-panel");

      const list = screen.getByTestId("profile-images-list");
      const images = [...list.querySelectorAll("img")];
      expect(images.map((i) => i.getAttribute("src"))).toEqual([
        "https://image.tmdb.org/t/p/w500/exampleSmithProfile.jpg",
        "https://image.tmdb.org/t/p/w500/exampleSmithProfile2.jpg",
      ]);
      expect(images.map((i) => i.alt)).toEqual([
        "Example Smith profile 1",
        "Example Smith profile 2",
      ]);
      for (const image of images) {
        expect(image.classList.contains("profile-image")).toBe(true);
      }
    });

    it("Should link to the IMDB name page and the Wikipedia page in new tabs", async () => {
      await searchAndSelectExamplePerson();
      await screen.findByTestId("person-panel");

      const links = screen.getAllByRole("link", { name: "Link" });
      expect(links.map((l) => l.getAttribute("href"))).toEqual([
        "https://www.imdb.com/name/nm9000000",
        "https://en.wikipedia.org/wiki/Example_Smith",
      ]);
      for (const link of links) {
        expect(link).toHaveAttribute("target", "_blank");
        expect(link).toHaveAttribute("rel", "noopener");
      }
    });

    it.each([
      ["no Wikipedia page", ""],
      ["a failed Wikipedia lookup", null],
    ])(
      "Should leave out the Wikipedia row for %s",
      async (_, wikipediaLink) => {
        server.use(
          http.get("/api/person", () =>
            HttpResponse.json({ ...personDataJson1, wikipediaLink }),
          ),
        );

        render(
          <MemoryRouter>
            <PersonPanel itemId="nm9000000" />
          </MemoryRouter>,
        );
        const panel = await screen.findByTestId("person-panel");

        expect(panel.textContent).toContain(
          "Example SmithIMDB:LinkCopyRank: 3Known For",
        );
        expect(panel.textContent).not.toContain("Wikipedia");
        expect(screen.getAllByRole("link", { name: "Link" })).toHaveLength(1);
        expect(
          screen.queryByRole("button", { name: "Copy Wikipedia link" }),
        ).toBeNull();
        expect(
          screen.getByRole("button", { name: "Copy IMDB link" }),
        ).toBeInTheDocument();
      },
    );

    it("Should not deselect the card when clicking inside the panel", async () => {
      const { personCard } = await searchAndSelectExamplePerson();
      const panel = await screen.findByTestId("person-panel");

      fireEvent.click(panel);
      expect(personCard.classList.contains("selected")).toBe(true);
      expect(personCard.classList.contains("expanded")).toBe(true);
    });
  });

  describe.each([
    [
      "the browser back button is used",
      (router: AppRouter) => act(() => router.navigate(-1)),
    ],
    [
      "the ESC key is pressed",
      () => {
        fireEvent.keyDown(window, { key: "Escape" });
      },
    ],
  ])("When %s while the person panel is expanded", (_, goBack) => {
    it("Should shrink the panel, then deselect the card and restore the results message", async () => {
      const { container, router, personCard } =
        await searchAndSelectExamplePerson();
      await screen.findByTestId("person-panel");

      await goBack(router);
      await waitFor(() => {
        expect(personCard.classList.contains("expanded")).toBe(false);
      });
      expect(personCard.classList.contains("selected")).toBe(true);
      expect(screen.queryByTestId("person-panel")).not.toBeInTheDocument();

      await waitFor(() => {
        expect(personCard.classList.contains("selected")).toBe(false);
      });
      expect(personCard.classList.contains("deselecting")).toBe(true);
      expect(
        container
          .querySelector(".results-container")
          ?.classList.contains("has-selection"),
      ).toBe(false);
    });
  });

  describe("When the person has no birthday", () => {
    it("Should leave out the birthday and the age", async () => {
      server.use(
        http.get("/api/person", () =>
          HttpResponse.json({ ...personDataJson1, birthday: null }),
        ),
      );

      render(
        <MemoryRouter>
          <PersonPanel itemId="nm9000000" />
        </MemoryRouter>,
      );
      const panel = await screen.findByTestId("person-panel");
      expect(panel.textContent).not.toContain("Birthday");
      expect(screen.queryByTestId("person-age")).toBeNull();
    });
  });

  describe("When the person is less than a year old", () => {
    it("Should show the age as '(<1)'", async () => {
      vi.useFakeTimers({ toFake: ["Date"], now: new Date(2026, 8, 28) });
      server.use(
        http.get("/api/person", () =>
          HttpResponse.json({ ...personDataJson1, birthday: "2026-01-15" }),
        ),
      );

      render(
        <MemoryRouter>
          <PersonPanel itemId="nm9000000" />
        </MemoryRouter>,
      );
      const panel = await screen.findByTestId("person-panel");
      expect(panel.textContent).toContain("BirthdayJan 15, 2026 (<1)");
    });
  });

  describe("When the person has missing data", () => {
    it("Should leave out the missing values, and the sections with nothing in them", async () => {
      server.use(
        http.get("/api/person", () =>
          HttpResponse.json({
            ...personDataJson1,
            image: null,
            imdbRank: null,
            knownForMovies: null,
            alsoKnownAs: [],
            biography: "",
            deathday: "2020-01-02",
            gender: "NotSetNotSpecified",
            homepage: null,
            wikipediaLink: "",
            placeOfBirth: null,
            profileImages: [],
          }),
        ),
      );

      render(
        <MemoryRouter>
          <PersonPanel itemId="nm9000000" />
        </MemoryRouter>,
      );
      const panel = await screen.findByTestId("person-panel");
      const text = panel.textContent;

      for (const expected of [
        "No imageExample SmithIMDB:LinkCopyKnown For DepartmentActing",
        "BirthdayApr 14, 1977 (42)DeathdayJan 2, 2020GenderNot specified",
      ]) {
        expect(text).toContain(expected);
      }
      expect(
        panel.querySelector(".detail-panel-top")?.textContent,
      ).not.toContain("—");
      for (const leftOut of [
        "Rank",
        "Wikipedia",
        "Also Known As",
        "Place of Birth",
        "Homepage",
        "Biography",
        "Profile Images",
        "None",
      ]) {
        expect(text).not.toContain(leftOut);
      }
      // "Known For" itself is left out; only "Known For Department" remains
      expect(text.match(/Known For/g)).toHaveLength(1);
    });
  });

  describe("When the person API returns an error", () => {
    it("Should show an error message", async () => {
      render(
        <MemoryRouter>
          <PersonPanel itemId="nm9999999" />
        </MemoryRouter>,
      );

      expect(
        await screen.findByText(
          "Loading person failed with status 404: Not a valid IMDB ID for mock. Please try another search.",
        ),
      ).toBeInTheDocument();
    });
  });

  describe("When a card inside the person panel is clicked", () => {
    it.each([
      [
        "Movie Cast Credits",
        "movie-cast-credits",
        "movie-cast-card",
        "Example Film",
        81002,
        "movie",
        "movie-panel",
      ],
      [
        "Movie Crew Credits",
        "movie-crew-credits",
        "movie-crew-card",
        "Example Produced Film",
        82001,
        "movie",
        "movie-panel",
      ],
      [
        "TV Series Cast Credits",
        "tv-series-cast-credits",
        "tv-series-cast-card",
        "Example Show",
        83001,
        "tvseries",
        "tv-series-panel",
      ],
    ])(
      "Should highlight the %s card and fly it to the corner, then replace the person panel with the card's own panel",
      async (_, cardType, testId, name, tmdbId, targetKind, targetTestId) => {
        const { currentUrl, container, personCard } =
          await searchAndSelectExamplePerson();
        const panel = await screen.findByTestId("person-panel");
        const card = findPanelCard(panel, testId, name);
        const section = card.closest("details");

        fireEvent.click(card);
        // Step 1: the URL names the card, which is selected and flies to the
        // panel's corner while the panel hands itself over to it
        expect(currentUrl()).toBe(
          `/person/nm9000000?q=1&cardType=${cardType}&cardId=${String(tmdbId)}`,
        );
        expect(card).toHaveClass("selected");
        expect(card).not.toHaveClass("expanded");
        expect(card.parentElement).toHaveClass("has-selection");
        expect(section).toHaveClass("has-child-selection");
        expect(section?.open).toBe(true);
        expect(panel).toHaveClass("has-child-selection");
        expect(personCard).toHaveClass("expanded");
        expect(screen.queryByTestId(targetTestId)).not.toBeInTheDocument();

        // Step 2: once the card has arrived, its item's own URL replaces the
        // person panel with the item's panel, hosted by a stand-in card that
        // grows out of the flown card's spot
        const targetPanel = await screen.findByTestId(targetTestId);
        expect(currentUrl()).toBe(`/${targetKind}/${String(tmdbId)}?q=1`);
        expect(panel).not.toBeInTheDocument();
        expect(personCard).not.toHaveClass("selected");
        expect(personCard).toHaveClass("deselecting");
        const targetCard = targetPanel.closest('[data-testid="search-card"]');
        expect(targetCard).not.toBe(personCard);
        expect(targetCard).toHaveClass("selected");
        expect(targetCard).toHaveClass("expanded");
        expect(targetCard).toHaveClass("grow-in");
        expect(targetCard).toHaveClass("stand-in");
        expect(
          container.querySelectorAll('[data-testid="search-card"].selected'),
        ).toHaveLength(1);
        expect(
          within(targetPanel).getByRole("heading", { name }),
        ).toBeInTheDocument();
      },
    );

    it("Should scroll to the top of the page once the new panel opens", async () => {
      const scrollTo = vi
        .spyOn(window, "scrollTo")
        .mockImplementation(() => undefined);
      await searchAndSelectExamplePerson();
      const panel = await screen.findByTestId("person-panel");

      fireEvent.click(findPanelCard(panel, "movie-cast-card", "Example Film"));
      expect(scrollTo).not.toHaveBeenCalled();
      await screen.findByTestId("movie-panel");
      expect(scrollTo).toHaveBeenCalledWith({ top: 0 });
    });

    it("Should fly the card home instead of opening its panel when the flying card is clicked again", async () => {
      const { currentUrl } = await searchAndSelectExamplePerson();
      const panel = await screen.findByTestId("person-panel");
      const card = findPanelCard(panel, "movie-cast-card", "Example Film");

      fireEvent.click(card);
      expect(card).toHaveClass("selected");
      fireEvent.click(card);
      await waitFor(() => {
        expect(currentUrl()).toBe("/person/nm9000000?q=1");
      });
      expect(card).not.toHaveClass("selected");
      expect(card).not.toHaveClass("highlighted");
      expect(card).toHaveClass("deselecting");
      expect(panel).not.toHaveClass("has-child-selection");

      // Waiting out the flight
      await act(
        () => new Promise((resolve) => setTimeout(resolve, CARD_FLY_MS + 100)),
      );
      expect(currentUrl()).toBe("/person/nm9000000?q=1");
      expect(screen.queryByTestId("movie-panel")).not.toBeInTheDocument();
    });

    it("Should shrink the new panel back into the card on browser back, which then flies home highlighted, and unhighlight it on a second back", async () => {
      const { currentUrl, container, personCard, goBack, goForward } =
        await searchAndSelectExamplePerson();
      const panel = await screen.findByTestId("person-panel");
      fireEvent.click(findPanelCard(panel, "movie-cast-card", "Example Film"));
      const targetPanel = await screen.findByTestId("movie-panel");
      const targetCard = targetPanel.closest('[data-testid="search-card"]');
      const cardUrl =
        "/person/nm9000000?q=1&cardType=movie-cast-credits&cardId=81002";

      await goBack();
      expect(currentUrl()).toBe(cardUrl);
      // The stand-in card shrinks back to card size first...
      expect(targetCard).toHaveClass("selected");
      expect(targetCard).not.toHaveClass("expanded");
      expect(targetPanel).not.toBeInTheDocument();
      expect(personCard).not.toHaveClass("selected");
      // ...then the person's own card hosts its panel again at once, with
      // the card in the corner the stand-in shrank into...
      await waitFor(() => {
        expect(personCard).toHaveClass("expanded");
      });
      expect(targetCard).not.toBeInTheDocument();
      const panelAgain = screen.getByTestId("person-panel");
      const card = findPanelCard(panelAgain, "movie-cast-card", "Example Film");
      // ...from where it flies home, highlighted, while the rest of the panel
      // comes back into view around it
      await waitFor(() => {
        expect(card).toHaveClass("highlighted");
      });
      expect(card).toHaveClass("deselecting");
      expect(card).not.toHaveClass("selected");
      expect(panelAgain).not.toHaveClass("has-child-selection");
      expect(card.parentElement).not.toHaveClass("has-selection");
      expect(card.closest("details")).not.toHaveClass("has-child-selection");
      expect(card.closest("details")?.open).toBe(true);
      expect(
        container.querySelectorAll('[data-testid="search-card"]'),
      ).toHaveLength(8);

      await goBack();
      expect(currentUrl()).toBe("/person/nm9000000?q=1");
      expect(card).not.toHaveClass("highlighted");
      expect(card).not.toHaveClass("selected");
      expect(card.closest("details")?.open).toBe(true);
      expect(personCard).toHaveClass("expanded");

      // Forward highlights the card where it is, with no flight (it's not
      // selected, which is what flies), and without opening its panel by
      // itself: that only ever follows a click
      await goForward();
      expect(currentUrl()).toBe(cardUrl);
      expect(card).toHaveClass("highlighted");
      expect(card).not.toHaveClass("selected");
      expect(panelAgain).not.toHaveClass("has-child-selection");
      await act(
        () => new Promise((resolve) => setTimeout(resolve, CARD_FLY_MS + 100)),
      );
      expect(currentUrl()).toBe(cardUrl);
      expect(screen.queryByTestId("movie-panel")).not.toBeInTheDocument();

      await goForward();
      expect(currentUrl()).toBe("/movie/81002?q=1");
      await screen.findByTestId("movie-panel");
      expect(personCard).toHaveClass("deselecting");
      expect(
        container.querySelectorAll('[data-testid="search-card"]'),
      ).toHaveLength(9);
    });

    it("Should push the URL without the card when the highlighted card is clicked, and nothing else", async () => {
      const { currentUrl, container, personCard, goBack, goForward } =
        await searchAndSelectExamplePerson();
      const panel = await screen.findByTestId("person-panel");
      fireEvent.click(findPanelCard(panel, "movie-cast-card", "Example Film"));
      await screen.findByTestId("movie-panel");
      await goBack();
      await waitFor(() => {
        expect(personCard).toHaveClass("expanded");
      });
      const card = findPanelCard(
        screen.getByTestId("person-panel"),
        "movie-cast-card",
        "Example Film",
      );
      await waitFor(() => {
        expect(card).toHaveClass("highlighted");
      });

      fireEvent.click(card);
      await waitFor(() => {
        expect(currentUrl()).toBe("/person/nm9000000?q=1");
      });
      expect(card).not.toHaveClass("highlighted");
      expect(card).not.toHaveClass("selected");
      expect(card.closest("details")?.open).toBe(true);
      expect(container.querySelectorAll(".highlighted")).toHaveLength(0);

      // The URL was pushed, not popped: the forward history (the panel that
      // was opened from the card) is gone, and back returns to the card
      // highlighted
      await goForward();
      expect(currentUrl()).toBe("/person/nm9000000?q=1");
      await goBack();
      expect(currentUrl()).toBe(
        "/person/nm9000000?q=1&cardType=movie-cast-credits&cardId=81002",
      );
    });
  });

  describe("When a person URL naming a card is loaded directly", () => {
    it("Should show the whole panel with the card highlighted in its place and only its section open", async () => {
      const url =
        "/person/nm9000000?q=1&cardType=movie-crew-credits&cardId=82001";
      const { currentUrl } = renderApp(url);
      const panel = await screen.findByTestId("person-panel");
      expect(panel).not.toHaveClass("has-child-selection");
      expect(
        within(panel).getByRole("heading", { level: 2 }),
      ).toBeInTheDocument();
      const card = findPanelCard(
        panel,
        "movie-crew-card",
        "Example Produced Film",
      );
      expect(card).toHaveClass("highlighted");
      expect(card).not.toHaveClass("selected");
      expect(card).not.toHaveClass("deselecting");
      expect(card.parentElement).not.toHaveClass("has-selection");
      const section = card.closest("details");
      expect(section).not.toHaveClass("has-child-selection");
      expect(section?.open).toBe(true);
      expect(
        screen.getByText("Movie Cast Credits").closest("details")?.open,
      ).toBe(false);

      await act(
        () => new Promise((resolve) => setTimeout(resolve, CARD_FLY_MS + 100)),
      );
      expect(currentUrl()).toBe(url);
      expect(screen.queryByTestId("movie-panel")).not.toBeInTheDocument();
    });
  });

  describe("When a crew credits section's filter buttons are used", () => {
    it("Should offer No filter, Director and Writer just under Movie Crew Credits, each role with its number of credits, with No filter chosen", async () => {
      await renderPersonWithCrewCredits();
      const group = filterGroup("Movie Crew Credits");

      expect(
        group.getAllByRole("button").map((b) => [b.textContent, b.ariaPressed]),
      ).toEqual([
        ["No filter", "true"],
        ["Director (1)", "false"],
        ["Writer (2)", "false"],
      ]);
      expect(cardTitles("movie-crew-card")).toHaveLength(5);
    });

    it("Should show only the movies directed, or only those written, one filter at a time", async () => {
      await renderPersonWithCrewCredits();
      const group = filterGroup("Movie Crew Credits");

      fireEvent.click(
        group.getByRole("button", { name: /^Director \(\d+\)$/ }),
      );
      expect(cardTitles("movie-crew-card")).toEqual(["Directed Film"]);
      expect(
        group.getByRole("button", { name: /^Director \(\d+\)$/ }),
      ).toHaveAttribute("aria-pressed", "true");
      expect(group.getByRole("button", { name: "No filter" })).toHaveAttribute(
        "aria-pressed",
        "false",
      );

      fireEvent.click(group.getByRole("button", { name: /^Writer \(\d+\)$/ }));
      expect(cardTitles("movie-crew-card")).toEqual([
        "Novel Film",
        "Written Film",
      ]);
      expect(
        group.getByRole("button", { name: /^Director \(\d+\)$/ }),
      ).toHaveAttribute("aria-pressed", "false");
      // The TV series section has its own filter
      expect(cardTitles("tv-series-crew-card")).toHaveLength(4);

      fireEvent.click(group.getByRole("button", { name: "No filter" }));
      expect(cardTitles("movie-crew-card")).toHaveLength(5);
    });

    it("Should offer Creator as well under TV Series Crew Credits, and filter by each", async () => {
      await renderPersonWithCrewCredits();
      const group = filterGroup("TV Series Crew Credits");

      expect(group.getAllByRole("button").map((b) => b.textContent)).toEqual([
        "No filter",
        "Director (1)",
        "Writer (1)",
        "Creator (1)",
      ]);

      fireEvent.click(group.getByRole("button", { name: /^Creator \(\d+\)$/ }));
      expect(cardTitles("tv-series-crew-card")).toEqual(["Created Show"]);
      fireEvent.click(
        group.getByRole("button", { name: /^Director \(\d+\)$/ }),
      );
      expect(cardTitles("tv-series-crew-card")).toEqual(["Directed Show"]);
      fireEvent.click(group.getByRole("button", { name: /^Writer \(\d+\)$/ }));
      expect(cardTitles("tv-series-crew-card")).toEqual(["Written Show"]);
      expect(cardTitles("movie-crew-card")).toHaveLength(5);
    });

    it("Should say None when no credit passes the filter", async () => {
      render(
        <MemoryRouter>
          <PersonPanel itemId="nm9000000" />
        </MemoryRouter>,
      );
      await screen.findByTestId("person-panel");
      const section = screen.getByText("Movie Crew Credits").closest("details");
      if (!section) throw new Error("Movie Crew Credits section not found");
      expect(cardTitles("movie-crew-card")).toEqual(["Example Produced Film"]);

      fireEvent.click(
        filterGroup("Movie Crew Credits").getByRole("button", {
          name: /^Director \(\d+\)$/,
        }),
      );
      expect(cardTitles("movie-crew-card")).toEqual([]);
      expect(within(section).getByText("None")).toBeInTheDocument();
      expect(
        filterGroup("Movie Crew Credits")
          .getAllByRole("button")
          .map((b) => b.textContent),
      ).toEqual(["No filter", "Director (0)", "Writer (0)"]);
    });
  });

  describe("When the person has several credits in the same title", () => {
    it("Should show one card per title in each section, naming every job or character once, and count titles", async () => {
      const panel = await renderPersonWithRepeatedCredits();

      expect(
        screen.getAllByTestId("movie-crew-card").map((c) => c.textContent),
      ).toEqual([
        "Example Produced FilmDirector, Producer, Screenplay, StoryAug 27, 2004",
        "Other FilmProducerAug 27, 2004",
      ]);
      expect(
        screen.getAllByTestId("movie-cast-card").map((c) => c.textContent),
      ).toEqual(["Example Old FilmExample Sidekick, Example TwinMar 5, 1999"]);
      expect(
        screen.getAllByTestId("tv-series-cast-card").map((c) => c.textContent),
      ).toEqual([
        "Example ShowExample Slayer, Example Vampire144 episodesFirst appearance:Mar 10, 1997",
      ]);
      expect(
        [...panel.querySelectorAll(".detail-sections > details > summary")]
          .map((s) => s.textContent)
          .filter((text) => text.includes("Credits")),
      ).toEqual([
        "Movie Cast Credits(1)",
        "Movie Crew Credits(2)",
        "TV Series Cast Credits(1)",
      ]);
    });

    it("Should count a title under every role the person had in it, and show it under each of those filters", async () => {
      await renderPersonWithRepeatedCredits();
      const group = filterGroup("Movie Crew Credits");

      expect(group.getAllByRole("button").map((b) => b.textContent)).toEqual([
        "No filter",
        "Director (1)",
        "Writer (1)",
      ]);

      for (const filter of ["Director (1)", "Writer (1)"]) {
        fireEvent.click(group.getByRole("button", { name: filter }));
        expect(cardTitles("movie-crew-card")).toEqual([
          "Example Produced Film",
        ]);
      }
    });
  });
});
