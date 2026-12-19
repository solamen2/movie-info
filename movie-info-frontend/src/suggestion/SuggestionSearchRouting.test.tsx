import {
  act,
  fireEvent,
  screen,
  waitFor,
  within,
} from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it } from "vitest";

import {
  findResultCards,
  renderApp,
  submitSearch,
  findSearchCard,
} from "../../tests/renderApp";

describe("SuggestionSearch routing", () => {
  describe("When a search is submitted", () => {
    it("Should put the query in the URL", async () => {
      const { currentUrl } = renderApp();
      submitSearch("1");
      expect(currentUrl()).toBe("/search?q=1");
      await findResultCards(8);
    });

    it("Should URL-encode the query", () => {
      const { currentUrl } = renderApp();
      submitSearch("a b&c");
      expect(currentUrl()).toBe("/search?q=a+b%26c");
    });
  });

  describe("When a card with a detail panel is clicked", () => {
    it.each([
      ["Example Movie", "/movie/tt0000001?q=1", "movie-panel"],
      ["Example TV Series", "/tvseries/tt10000002?q=1", "tv-series-panel"],
      ["Example Smith", "/person/nm9000000?q=1", "person-panel"],
    ])(
      "Should navigate %s to %s and show the panel",
      async (name, expectedUrl, panelTestId) => {
        const { currentUrl } = renderApp();
        submitSearch("1");
        const card = await findSearchCard(name);
        fireEvent.click(card);
        expect(currentUrl()).toBe(expectedUrl);
        expect(card.classList.contains("selected")).toBe(true);
        await screen.findByTestId(panelTestId);
        expect(card.classList.contains("expanded")).toBe(true);
      },
    );
  });

  describe("When a card without a detail panel is clicked", () => {
    it("Should add the card to the URL and remove it again on a second click", async () => {
      const { currentUrl } = renderApp();
      submitSearch("2");
      const card = await findSearchCard("Example Video Game");
      fireEvent.click(card);
      expect(currentUrl()).toBe("/search?q=2&selected=tt0100008");
      expect(card.classList.contains("selected")).toBe(true);
      expect(card.classList.contains("expanded")).toBe(false);

      fireEvent.click(card);
      await waitFor(() => {
        expect(currentUrl()).toBe("/search?q=2");
      });
      expect(card.classList.contains("selected")).toBe(false);
      expect(card.classList.contains("deselecting")).toBe(true);
    });

    it("Should highlight the card when its URL is loaded directly", async () => {
      renderApp("/search?q=2&selected=tt0100008");
      const card = await findSearchCard("Example Video Game");
      expect(card.classList.contains("selected")).toBe(true);
      expect(card.classList.contains("expanded")).toBe(false);
    });
  });

  describe("When ESC is pressed while a detail panel is open", () => {
    it("Should go back in history to the search results URL", async () => {
      const { currentUrl, router, goForward } = renderApp();
      submitSearch("1");
      const card = await findSearchCard("Example Movie");
      fireEvent.click(card);
      await screen.findByTestId("movie-panel");
      const movieLocationKey = router.state.location.key;

      fireEvent.keyDown(window, { key: "Escape" });
      await waitFor(() => {
        expect(currentUrl()).toBe("/search?q=1");
      });
      await waitFor(() => {
        expect(card.classList.contains("selected")).toBe(false);
      });
      expect(card.classList.contains("deselecting")).toBe(true);
      expect(screen.queryByTestId("movie-panel")).not.toBeInTheDocument();
      await findResultCards(8);

      // It popped history rather than pushing, so forward returns to the
      // very same movie history entry.
      await goForward();
      expect(currentUrl()).toBe("/movie/tt0000001?q=1");
      expect(router.state.location.key).toBe(movieLocationKey);
    });
  });

  describe("When the browser back and forward buttons are used", () => {
    it("Should close and reopen the detail panel", async () => {
      const { currentUrl, goBack, goForward } = renderApp();
      submitSearch("1");
      const card = await findSearchCard("Example Movie");
      fireEvent.click(card);
      const panel = await screen.findByTestId("movie-panel");
      expect(card.classList.contains("expanded")).toBe(true);

      await goBack();
      expect(currentUrl()).toBe("/search?q=1");
      // The panel shrinks first, then the card flies home.
      expect(card.classList.contains("expanded")).toBe(false);
      expect(panel).not.toBeInTheDocument();
      expect(card.classList.contains("selected")).toBe(true);
      await waitFor(() => {
        expect(card.classList.contains("selected")).toBe(false);
      });
      expect(card.classList.contains("deselecting")).toBe(true);

      await goForward();
      expect(currentUrl()).toBe("/movie/tt0000001?q=1");
      expect(card.classList.contains("selected")).toBe(true);
      expect(card.classList.contains("deselecting")).toBe(false);
      expect(card.classList.contains("expanded")).toBe(false);
      await screen.findByTestId("movie-panel");
      expect(card.classList.contains("expanded")).toBe(true);
    });

    it("Should restore an earlier search, including the input text", async () => {
      const { currentUrl, goBack, goForward } = renderApp();
      const input = submitSearch("1");
      await findResultCards(8);
      submitSearch("2");
      await findResultCards(5);
      expect(currentUrl()).toBe("/search?q=2");

      await goBack();
      expect(currentUrl()).toBe("/search?q=1");
      expect(input).toHaveValue("1");
      await findResultCards(8);
      expect(screen.getByText("Example Movie")).toBeInTheDocument();

      await goForward();
      expect(currentUrl()).toBe("/search?q=2");
      expect(input).toHaveValue("2");
      await findResultCards(5);
      expect(screen.getByText("Example Video Game")).toBeInTheDocument();
    });

    it("Should drop an open panel when going back to a different search", async () => {
      const { currentUrl, goBack, container } = renderApp();
      submitSearch("2");
      await findResultCards(5);
      submitSearch("1");
      const card = await findSearchCard("Example Movie");
      fireEvent.click(card);
      await screen.findByTestId("movie-panel");

      await goBack();
      await goBack();
      expect(currentUrl()).toBe("/search?q=2");
      await findResultCards(5);
      expect(screen.queryByTestId("movie-panel")).not.toBeInTheDocument();
      expect(container.querySelectorAll(".result-card.selected")).toHaveLength(
        0,
      );
      expect(
        container.querySelector(".results-container.has-selection"),
      ).toBeNull();
    });
  });

  describe("When a search URL is loaded directly", () => {
    it("Should run the search and fill in the input", async () => {
      renderApp("/search?q=1");
      expect(
        screen.getByRole("searchbox", {
          name: "Search movies, people, and TV shows",
        }),
      ).toHaveValue("1");
      await findResultCards(8);
      expect(screen.getByText("Example Movie")).toBeInTheDocument();
    });

    it("Should show an empty search page without a query", () => {
      renderApp("/search");
      expect(
        screen.getByRole("searchbox", {
          name: "Search movies, people, and TV shows",
        }),
      ).toHaveValue("");
      expect(screen.queryByText(/results\./)).not.toBeInTheDocument();
    });
  });

  describe("When a detail URL with a query is loaded directly", () => {
    it.each([
      ["/movie/tt0000001?q=1", "movie-panel", "Example Movie"],
      ["/tvseries/tt10000002?q=1", "tv-series-panel", "Example TV Series"],
      ["/person/nm9000000?q=1", "person-panel", "Example Smith"],
    ])(
      "Should show the panel for %s at once and load the results behind it",
      async (url, panelTestId, name) => {
        const { container, currentUrl, router } = renderApp(url);
        const panel = await screen.findByTestId(panelTestId);
        const card = panel.closest('[data-testid="search-card"]');
        expect(card?.classList.contains("selected")).toBe(true);
        expect(card?.classList.contains("expanded")).toBe(true);

        // Once the results arrive, the same panel is hosted by the real card,
        // and there is exactly one card for the item.
        await waitFor(() => {
          expect(
            container.querySelectorAll('[data-testid="search-card"]'),
          ).toHaveLength(8);
        });
        expect(screen.getByTestId(panelTestId)).toBe(panel);
        expect(
          container.querySelectorAll(
            '[data-testid="search-card"].selected.expanded',
          ),
        ).toHaveLength(1);

        // Editing the URL back to the results shows the grid.
        await act(() => router.navigate("/search?q=1"));
        expect(currentUrl()).toBe("/search?q=1");
        await waitFor(() => {
          expect(
            container.querySelectorAll('[data-testid="search-card"].selected'),
          ).toHaveLength(0);
        });
        expect(await findSearchCard(name)).not.toHaveClass("expanded");
      },
    );
  });

  describe("When a detail URL with a TMDB id is loaded directly", () => {
    it("Should show the panel in a stand-in card ahead of the results", async () => {
      const { container } = renderApp("/person/2?q=1");
      const panel = await screen.findByTestId("person-panel");
      const card = panel.closest('[data-testid="search-card"]');
      expect(card).toHaveClass("selected");
      expect(card).toHaveClass("expanded");
      expect(
        within(panel).getByRole("heading", { name: "Example Brown" }),
      ).toBeInTheDocument();

      // An item known by TMDB id matches no search result (those carry IMDB
      // ids), so the stand-in card stays, ahead of the results.
      await waitFor(() => {
        expect(
          container.querySelectorAll('[data-testid="search-card"]'),
        ).toHaveLength(9);
      });
      expect(container.querySelector('[data-testid="search-card"]')).toBe(card);
      expect(
        container.querySelectorAll(
          '[data-testid="search-card"].selected.expanded',
        ),
      ).toHaveLength(1);
      expect(screen.getByTestId("person-panel")).toBe(panel);
    });
  });

  describe("When a detail URL without a query is loaded directly", () => {
    it("Should show the panel by itself", async () => {
      const { container } = renderApp("/movie/tt0000001");
      await screen.findByTestId("movie-panel");
      expect(
        container.querySelectorAll('[data-testid="search-card"]'),
      ).toHaveLength(1);
      expect(
        screen.getByRole("searchbox", {
          name: "Search movies, people, and TV shows",
        }),
      ).toHaveValue("");
    });

    it("Should use the panel named by the URL for the item", async () => {
      renderApp("/person/nm9000000");
      await screen.findByTestId("person-panel");
      expect(screen.queryByTestId("movie-panel")).not.toBeInTheDocument();
    });
  });

  describe("When an unknown URL is loaded", () => {
    it("Should say that there is no such page, with a link to the search and the footer", () => {
      const { currentUrl } = renderApp("/nonsense");

      expect(currentUrl()).toBe("/nonsense");
      expect(
        screen.getByRole("heading", { name: "Page not found" }),
      ).toBeInTheDocument();
      expect(document.title).toBe("Page not found – Movie Info");
      expect(document.querySelector("footer")).not.toBeNull();

      fireEvent.click(
        within(screen.getByTestId("not-found-page")).getByRole("link", {
          name: "Search",
        }),
      );
      expect(currentUrl()).toBe("/search");
    });
  });

  describe("When ESC is pressed in the search box", () => {
    it("Should leave the open panel alone", async () => {
      const { currentUrl } = renderApp("/movie/tt0000001?q=1");
      await screen.findByTestId("movie-panel");

      fireEvent.keyDown(
        screen.getByRole("searchbox", {
          name: "Search movies, people, and TV shows",
        }),
        { key: "Escape" },
      );
      await act(() => new Promise((resolve) => setTimeout(resolve, 20)));

      expect(currentUrl()).toBe("/movie/tt0000001?q=1");
      expect(screen.getByTestId("movie-panel")).toBeInTheDocument();
    });
  });

  describe("When ESC has already been acted on by something else", () => {
    it("Should leave the open panel alone", async () => {
      const { currentUrl } = renderApp("/movie/tt0000001?q=1");
      await screen.findByTestId("movie-panel");
      const event = new KeyboardEvent("keydown", {
        key: "Escape",
        bubbles: true,
        cancelable: true,
      });
      event.preventDefault();

      act(() => {
        document.body.dispatchEvent(event);
      });
      await act(() => new Promise((resolve) => setTimeout(resolve, 20)));

      expect(currentUrl()).toBe("/movie/tt0000001?q=1");
    });
  });

  describe("When a panel was opened directly, with nothing of the app to go back to", () => {
    // What the browser says of a page opened from a link or a bookmark (see
    // historyEntries)
    beforeEach(() => {
      Object.defineProperty(window, "navigation", {
        value: Object.assign(new EventTarget(), { canGoBack: false }),
        configurable: true,
      });
    });
    afterEach(() => {
      Reflect.deleteProperty(window, "navigation");
    });

    it("Should close the panel on ESC by going to the search behind it, in place of the panel's history entry", async () => {
      const { currentUrl, router } = renderApp("/movie/tt0000001?q=1");
      await screen.findByTestId("movie-panel");

      fireEvent.keyDown(window, { key: "Escape" });

      await waitFor(() => {
        expect(currentUrl()).toBe("/search?q=1");
      });
      expect(router.state.historyAction).toBe("REPLACE");
      await findResultCards(8);
      expect(screen.queryByTestId("movie-panel")).not.toBeInTheDocument();
    });

    it("Should deselect a card without a panel on a second click the same way", async () => {
      const { currentUrl, router } = renderApp(
        "/search?q=2&selected=tt0100008",
      );
      const card = await findSearchCard("Example Video Game");
      expect(card.classList.contains("selected")).toBe(true);

      fireEvent.click(card);

      expect(currentUrl()).toBe("/search?q=2");
      expect(router.state.historyAction).toBe("REPLACE");
      expect(card.classList.contains("selected")).toBe(false);
    });
  });
});
