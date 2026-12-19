import { act, fireEvent, screen } from "@testing-library/react";
import { delay, http, HttpResponse } from "msw";
import { afterEach, describe, expect, it, vi } from "vitest";

import searchDataJson1 from "../../tests/mocks/data/searchData1.json" with { type: "json" };
import { server } from "../../tests/mocks/node";
import {
  findResultCards,
  renderApp,
  submitSearch,
} from "../../tests/renderApp";
import { SEARCH_AUTO_SUBMIT_MS } from "../utilities/constants";

function typeQuery(value: string) {
  fireEvent.change(
    screen.getByRole("searchbox", {
      name: "Search movies, people, and TV shows",
    }),
    { target: { value } },
  );
}

function wait(milliseconds: number) {
  act(() => {
    vi.advanceTimersByTime(milliseconds);
  });
}

// screen.logTestingPlaygroundURL();
describe("SuggestionSearch", () => {
  describe("When using search terms with results", () => {
    it("Should return search results", async () => {
      renderApp();
      submitSearch("1");
      await findResultCards(8);
      // The number of results is only ever mentioned when it is zero
      expect(screen.queryByText(/results\./)).not.toBeInTheDocument();

      submitSearch("2");
      await findResultCards(5);
    });
  });
  describe("When the search box has text in it", () => {
    it("Should offer a clear button that empties the box, focuses it, and keeps the results", async () => {
      const { currentUrl } = renderApp();
      const searchQueryInput = screen.getByRole("searchbox", {
        name: "Search movies, people, and TV shows",
      });
      expect(screen.queryByRole("button", { name: "Clear search" })).toBeNull();

      fireEvent.change(searchQueryInput, { target: { value: "1" } });
      fireEvent.click(screen.getByRole("button", { name: "Search" }));
      await findResultCards(8);
      fireEvent.click(screen.getByRole("button", { name: "Clear search" }));

      expect(searchQueryInput).toHaveValue("");
      expect(searchQueryInput).toHaveFocus();
      expect(screen.queryByRole("button", { name: "Clear search" })).toBeNull();
      await findResultCards(8);
      expect(currentUrl()).toBe("/search?q=1");
    });
  });
  describe("When using search terms with no results", () => {
    it("Should show 'No results. Please try another search.'", async () => {
      renderApp();
      submitSearch("empty");
      const noSearchResults = await screen.findByText(
        "No results. Please try another search.",
      );
      expect(noSearchResults).toBeInTheDocument();
      // Nothing is on its way any more
      expect(noSearchResults.querySelector(".spinner")).toBeNull();
    });
  });
  describe("When using a bad search term", () => {
    it("Should show the 404 error and suggest another search", async () => {
      renderApp();
      submitSearch("error");
      const errorSearchResults = await screen.findByText(
        "Search failed with status 404: Not a valid search query for mock. Please try another search.",
      );
      expect(errorSearchResults).toBeInTheDocument();
    });
  });
  describe("When a search is still running", () => {
    it("Should say so until the results arrive", async () => {
      server.use(
        http.get("/api/search", async () => {
          await delay(100);
          return HttpResponse.json(searchDataJson1);
        }),
      );
      renderApp("/search?q=1");

      const status = screen.getByRole("status");
      expect(status).toHaveTextContent("Searching…");
      // The spinner is decoration beside that text, hidden from screen readers
      expect(status.querySelector(".spinner")).toHaveAttribute(
        "aria-hidden",
        "true",
      );
      await findResultCards(8);
      expect(screen.queryByRole("status")).not.toBeInTheDocument();
    });
  });
  describe("When the search is answered with something other than search results", () => {
    it.each([
      ["an item instead of a list", { itemID: "tt1" }],
      ["a list of items without ids", [{ name: "Alien" }]],
    ])("Should show an error for %s", async (_, answer) => {
      server.use(http.get("/api/search", () => HttpResponse.json(answer)));
      renderApp("/search?q=1");

      expect(await screen.findByRole("alert")).toHaveTextContent(
        "Search failed because the server's answer could not be read. Please try again.",
      );
      expect(screen.queryByRole("status")).not.toBeInTheDocument();
    });
  });
  describe("When a search query is typed without being submitted", () => {
    afterEach(() => {
      vi.useRealTimers();
    });

    it("Should submit the query once there has been no input for a while", async () => {
      vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
      const { currentUrl } = renderApp();
      typeQuery("1");
      wait(SEARCH_AUTO_SUBMIT_MS - 1);
      expect(currentUrl()).toBe("/search");
      wait(1);
      expect(currentUrl()).toBe("/search?q=1");

      vi.useRealTimers();
      await findResultCards(8);
    });

    it("Should start waiting again on every input", () => {
      vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
      const { currentUrl } = renderApp();
      typeQuery("1");
      wait(SEARCH_AUTO_SUBMIT_MS - 1);
      typeQuery("2");
      wait(SEARCH_AUTO_SUBMIT_MS - 1);
      expect(currentUrl()).toBe("/search");
      wait(1);
      expect(currentUrl()).toBe("/search?q=2");
    });

    it("Should not submit an empty query", () => {
      vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
      const { currentUrl } = renderApp("/search?q=1");
      typeQuery(" ");
      wait(SEARCH_AUTO_SUBMIT_MS * 2);
      expect(currentUrl()).toBe("/search?q=1");
    });

    it("Should not submit a query again that the Search button already submitted", () => {
      vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
      const { router } = renderApp();
      typeQuery("1");
      fireEvent.click(screen.getByRole("button", { name: "Search" }));
      const locationKey = router.state.location.key;
      wait(SEARCH_AUTO_SUBMIT_MS * 2);
      expect(router.state.location.key).toBe(locationKey);
    });
  });
  describe("When a query is refined by typing, with pauses", () => {
    afterEach(() => {
      vi.useRealTimers();
    });

    it("Should give the first query a history entry, and replace it with each refinement, so that going back takes one step", async () => {
      vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
      const { currentUrl, goBack, router } = renderApp();

      typeQuery("ex");
      wait(SEARCH_AUTO_SUBMIT_MS);
      expect(currentUrl()).toBe("/search?q=ex");
      expect(router.state.historyAction).toBe("PUSH");

      typeQuery("exam");
      wait(SEARCH_AUTO_SUBMIT_MS);
      expect(currentUrl()).toBe("/search?q=exam");
      expect(router.state.historyAction).toBe("REPLACE");

      typeQuery("1");
      wait(SEARCH_AUTO_SUBMIT_MS);
      expect(currentUrl()).toBe("/search?q=1");
      expect(router.state.historyAction).toBe("REPLACE");

      vi.useRealTimers();
      await findResultCards(8);
      await goBack();
      expect(currentUrl()).toBe("/search");
    });

    it("Should add a history entry for a query typed while a panel is open, and for one submitted with the Search button", async () => {
      const { currentUrl, router } = renderApp("/movie/tt0000001?q=1");
      await screen.findByTestId("movie-panel");

      vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
      typeQuery("2");
      wait(SEARCH_AUTO_SUBMIT_MS);
      expect(currentUrl()).toBe("/search?q=2");
      expect(router.state.historyAction).toBe("PUSH");

      submitSearch("1");
      expect(currentUrl()).toBe("/search?q=1");
      expect(router.state.historyAction).toBe("PUSH");
    });
  });
  describe("When a query has spaces around it", () => {
    afterEach(() => {
      vi.useRealTimers();
    });

    it("Should search for it without them when submitted, and show it so", async () => {
      const { currentUrl } = renderApp();
      const searchQueryInput = submitSearch("  1 ");

      expect(currentUrl()).toBe("/search?q=1");
      expect(searchQueryInput).toHaveValue("1");
      await findResultCards(8);
    });

    it("Should leave a space typed after the query alone, without searching again", () => {
      vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
      const { router } = renderApp();
      typeQuery("ex ");
      wait(SEARCH_AUTO_SUBMIT_MS);
      expect(router.state.location.search).toBe("?q=ex");
      expect(screen.getByRole("searchbox")).toHaveValue("ex ");

      const locationKey = router.state.location.key;
      typeQuery("ex  ");
      wait(SEARCH_AUTO_SUBMIT_MS * 2);
      expect(router.state.location.key).toBe(locationKey);
    });
  });
  describe("When a search fails after a newer one has been started", () => {
    it("Should show the newer search's results, without the older one's error", async () => {
      server.use(
        http.get("/api/search", async ({ request }) => {
          if (new URL(request.url).searchParams.get("searchQuery") === "1") {
            return HttpResponse.json(searchDataJson1);
          }
          // Answered only after the next search has been started
          await delay(50);
          return new HttpResponse(null, { status: 500 });
        }),
      );
      renderApp("/search?q=slow");
      await act(() => delay(10));
      submitSearch("1");

      await findResultCards(8);
      await act(() => delay(100));
      expect(screen.queryByRole("alert")).toBeNull();
      await findResultCards(8);
    });

    it("Should clear an error once a repeated search succeeds", async () => {
      server.use(
        http.get("/api/search", () => new HttpResponse(null, { status: 500 }), {
          once: true,
        }),
      );
      renderApp("/search?q=1");
      expect(await screen.findByRole("alert")).toBeInTheDocument();

      fireEvent.click(screen.getByRole("button", { name: "Search" }));
      await findResultCards(8);
      expect(screen.queryByRole("alert")).toBeNull();
    });
  });
  describe("When the data source behind the search is down", () => {
    it("Should say so, and to try again", async () => {
      server.use(
        http.get("/api/search", () =>
          HttpResponse.json(
            { title: "Bad Gateway", status: 502 },
            { status: 502 },
          ),
        ),
      );
      renderApp("/search?q=1");

      expect(await screen.findByRole("alert")).toHaveTextContent(
        "Search failed because a data source it needs is unavailable. Please try again in a moment.",
      );
    });
  });
});
