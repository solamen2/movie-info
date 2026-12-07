import { act, fireEvent, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import { findResultCards, renderApp } from "../../tests/renderApp";
import { SEARCH_AUTO_SUBMIT_MS } from "../utilities/constants";

function typeQuery(value: string) {
  fireEvent.change(
    screen.getByRole("textbox", {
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
      const searchQueryInput = screen.getByRole("textbox", {
        name: "Search movies, people, and TV shows",
      });
      fireEvent.change(searchQueryInput, { target: { value: "1" } });
      const searchButton = screen.getByRole("button", { name: "Search" });
      fireEvent.click(searchButton);
      await findResultCards(8);
      // The number of results is only ever mentioned when it is zero
      expect(screen.queryByText(/results\./)).not.toBeInTheDocument();

      fireEvent.change(searchQueryInput, { target: { value: "2" } });
      fireEvent.click(searchButton);
      await findResultCards(5);
    });
  });
  describe("When the search box has text in it", () => {
    it("Should offer a clear button that empties the box, focuses it, and keeps the results", async () => {
      const { currentUrl } = renderApp();
      const searchQueryInput = screen.getByRole("textbox", {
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
      const searchQueryInput = screen.getByRole("textbox", {
        name: "Search movies, people, and TV shows",
      });
      fireEvent.change(searchQueryInput, { target: { value: "empty" } });
      const searchButton = screen.getByRole("button", { name: "Search" });
      fireEvent.click(searchButton);
      const noSearchResults = await screen.findByText(
        "No results. Please try another search.",
      );
      expect(noSearchResults).toBeInTheDocument();
    });
  });
  describe("When using a bad search term", () => {
    it("Should show the 404 error and suggest another search", async () => {
      renderApp();
      const searchQueryInput = screen.getByRole("textbox", {
        name: "Search movies, people, and TV shows",
      });
      fireEvent.change(searchQueryInput, { target: { value: "error" } });
      const searchButton = screen.getByRole("button", { name: "Search" });
      fireEvent.click(searchButton);
      const errorSearchResults = await screen.findByText(
        "Search failed with status 404: Not a valid search query for mock. Please try another search.",
      );
      expect(errorSearchResults).toBeInTheDocument();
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
});
