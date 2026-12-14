import { fireEvent, screen, waitFor } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { renderApp, submitSearch } from "../../tests/renderApp";

// screen.logTestingPlaygroundURL();
describe("SuggestionSearchCard", () => {
  // The mock backend answers the search "1" with 8 cards and "2" with 6
  it.each([
    [
      "person",
      "1",
      "Example Smith",
      "Example SmithSearch Type: PersonRank: 3Known For: Actress, Example Film",
    ],
    [
      "movie",
      "1",
      "Example Movie",
      "Example MovieSearch Type: MediaMedia Type: MovieRank: 4444Known For: Example Jones, Example BrownYear: 2016",
    ],
    [
      "TV series",
      "1",
      "Example TV Series",
      "Example TV SeriesSearch Type: MediaMedia Type: TV SeriesRank: 4444Known For: John Smith, James JohnsonYears: 2001-2003",
    ],
    [
      "TV mini series",
      "1",
      "Example TV Mini Series",
      "Example TV Mini SeriesSearch Type: MediaMedia Type: TV Mini SeriesRank: 4444Known For: Maria Garcia, James SmithYears: 1982-1982",
    ],
    [
      "TV movie",
      "1",
      "Example TV Movie",
      "No imageExample TV MovieSearch Type: MediaMedia Type: TV MovieRank: 188333Known For: Michael Smith, David SmithYear: 2017",
    ],
    [
      "TV special",
      "1",
      "Example TV Special",
      "Example TV SpecialSearch Type: MediaMedia Type: TV SpecialRank: 1930011Known For: Maria Rodriguez, Mary SmithYear: 1999",
    ],
    [
      "TV short",
      "1",
      "Example TV Short",
      "Example TV ShortSearch Type: MediaMedia Type: TV ShortRank: 2000Known For: Maria Martinez, James JohnsonYear: 1982",
    ],
    [
      "short",
      "1",
      "Example Short",
      "Example ShortSearch Type: MediaMedia Type: ShortRank: 1124Known For: David Johnson, Maria HernandezYear: 1934",
    ],
    [
      "video game",
      "2",
      "Example Video Game",
      "Example Video GameSearch Type: MediaMedia Type: Video GameRank: 989Known For: Action, Adventure, Sci-FiYear: 1996",
    ],
    [
      "video",
      "2",
      "Example Video",
      "Example VideoSearch Type: MediaMedia Type: VideoRank: 65439Known For: Robert Johnson, James WilliamsYear: 2016",
    ],
    [
      "music video",
      "2",
      "Example Music Video",
      "Example Music VideoSearch Type: MediaMedia Type: Music VideoRank: 4455Known For: James Brown, Jose GarciaYear: 2001",
    ],
    [
      "podcast series",
      "2",
      "Example Podcast Series",
      "Example Podcast SeriesSearch Type: MediaMedia Type: Podcast SeriesRank: 27Known For: Maria Gonzalez, David BrownYear: 1992",
    ],
  ])(
    "Should only show the %s search card's data fields",
    async (_, searchText, name, cardText) => {
      renderApp();
      submitSearch(searchText);

      const card = (await screen.findByText(name)).closest(
        '[data-testid="search-card"]',
      );
      expect(card?.textContent).toMatch(cardText);
    },
  );

  // Selection / deselection animation tests

  describe("When a search card is selected", () => {
    it("Should mark the results container with has-selection so other cards fade via CSS", async () => {
      const { container } = renderApp();
      submitSearch("1");

      const resultsContainer = container.querySelector(".results-container");
      if (!resultsContainer) {
        throw new Error("results-container not found");
      }
      const personText = await screen.findByText("Example Smith");
      const personCard = personText.closest('[data-testid="search-card"]');
      if (!personCard) {
        throw new Error("Person search card not found");
      }

      expect(resultsContainer.classList.contains("has-selection")).toBe(false);
      fireEvent.click(personCard);
      expect(resultsContainer.classList.contains("has-selection")).toBe(true);
      expect(personCard.classList.contains("selected")).toBe(true);
    });

    it("Should set --orig-x and --orig-y CSS variables on the card so CSS can translate it to the upper-left", async () => {
      renderApp();
      submitSearch("1");

      const personText = await screen.findByText("Example Smith");
      const personCard = personText.closest<HTMLDivElement>(
        '[data-testid="search-card"]',
      );
      if (!personCard) {
        throw new Error("Person search card not found");
      }

      expect(personCard.style.getPropertyValue("--orig-x")).toBe("");
      expect(personCard.style.getPropertyValue("--orig-y")).toBe("");
      fireEvent.click(personCard);
      // The variables are set unconditionally on selection (values come from
      // layout offsets, which are 0 in JSDOM but the property must exist).
      expect(personCard.style.getPropertyValue("--orig-x")).toMatch(/px$/);
      expect(personCard.style.getPropertyValue("--orig-y")).toMatch(/px$/);
    });
  });

  describe("When a selected search card is deselected by clicking it again", () => {
    it("Should remove has-selection from the container and selected from the card so CSS reverses the animation", async () => {
      const { container } = renderApp();
      submitSearch("1");

      const resultsContainer = container.querySelector(".results-container");
      if (!resultsContainer) {
        throw new Error("results-container not found");
      }
      const personText = await screen.findByText("Example Smith");
      const personCard = personText.closest('[data-testid="search-card"]');
      if (!personCard) {
        throw new Error("Person search card not found");
      }

      fireEvent.click(personCard);
      expect(resultsContainer.classList.contains("has-selection")).toBe(true);
      expect(personCard.classList.contains("selected")).toBe(true);
      expect(personCard.classList.contains("deselecting")).toBe(false);
      fireEvent.click(personCard);
      expect(resultsContainer.classList.contains("has-selection")).toBe(false);
      expect(personCard.classList.contains("selected")).toBe(false);
      expect(personCard.classList.contains("deselecting")).toBe(true);
      fireEvent.click(personCard);
      expect(resultsContainer.classList.contains("has-selection")).toBe(true);
      expect(personCard.classList.contains("selected")).toBe(true);
      expect(personCard.classList.contains("deselecting")).toBe(false);
    });
  });

  describe("When a selected search card is deselected via the ESC key", () => {
    it("Should clear the selection state so CSS reverses the animation", async () => {
      const { container } = renderApp();
      submitSearch("1");

      const resultsContainer = container.querySelector(".results-container");
      if (!resultsContainer) {
        throw new Error("results-container not found");
      }
      const personText = await screen.findByText("Example Smith");
      const personCard = personText.closest('[data-testid="search-card"]');
      if (!personCard) {
        throw new Error("Person search card not found");
      }

      fireEvent.click(personCard);
      expect(personCard.classList.contains("selected")).toBe(true);
      expect(resultsContainer.classList.contains("has-selection")).toBe(true);

      fireEvent.keyDown(window, { key: "Escape" });
      await waitFor(() => {
        expect(personCard.classList.contains("selected")).toBe(false);
      });
      expect(resultsContainer.classList.contains("has-selection")).toBe(false);
    });

    it("Should go back to the previous URL when ESC is pressed and no card is selected", async () => {
      const { container, currentUrl } = renderApp();
      const searchQueryInput = submitSearch("1");
      await screen.findByText("Example Smith");
      expect(currentUrl()).toBe("/search?q=1");

      fireEvent.keyDown(window, { key: "Escape" });
      await waitFor(() => {
        expect(currentUrl()).toBe("/search");
      });
      expect(
        container.querySelectorAll('[data-testid="search-card"]'),
      ).toHaveLength(0);
      expect(searchQueryInput).toHaveValue("");
    });
  });

  describe("When the search button is clicked while a card is selected", () => {
    it("Should clear the selection and run the new search", async () => {
      const { container } = renderApp();
      submitSearch("1");

      const personText = await screen.findByText("Example Smith");
      const personCard = personText.closest('[data-testid="search-card"]');
      if (!personCard) {
        throw new Error("Person search card not found");
      }
      fireEvent.click(personCard);
      expect(personCard.classList.contains("selected")).toBe(true);

      const resultsContainer = container.querySelector(".results-container");
      if (!resultsContainer) {
        throw new Error("results-container not found");
      }
      expect(resultsContainer.classList.contains("has-selection")).toBe(true);

      submitSearch("2");

      // New results render, and nothing should be selected.
      const videoGameText = await screen.findByText("Example Video Game");
      expect(videoGameText).toBeInTheDocument();
      const resultsContainerAfter =
        container.querySelector(".results-container");
      expect(resultsContainerAfter?.classList.contains("has-selection")).toBe(
        false,
      );
      const selectedCards = container.querySelectorAll(".result-card.selected");
      expect(selectedCards.length).toBe(0);
    });
  });

  describe("When a card is deselected via the ESC key", () => {
    it("Should add a .deselecting class to that card so the exit animation plays", async () => {
      renderApp();
      submitSearch("1");

      const personText = await screen.findByText("Example Smith");
      const personCard = personText.closest<HTMLDivElement>(
        '[data-testid="search-card"]',
      );
      if (!personCard) {
        throw new Error("Person search card not found");
      }

      fireEvent.click(personCard);
      expect(personCard.classList.contains("selected")).toBe(true);

      fireEvent.keyDown(window, { key: "Escape" });
      await waitFor(() => {
        expect(personCard.classList.contains("selected")).toBe(false);
      });
      expect(personCard.classList.contains("deselecting")).toBe(true);
    });
  });

  describe("When a card has never been selected", () => {
    it("Should not have the .deselecting class", async () => {
      const { container } = renderApp();
      submitSearch("1");

      await screen.findByText("Example Smith");
      const deselecting = container.querySelectorAll(
        ".result-card.deselecting",
      );
      expect(deselecting.length).toBe(0);
    });
  });

  describe("When re-selecting a card that was just deselected", () => {
    it("Should clear .deselecting and add .selected so the entry animation plays cleanly", async () => {
      renderApp();
      submitSearch("1");

      const personText = await screen.findByText("Example Smith");
      const personCard = personText.closest<HTMLDivElement>(
        '[data-testid="search-card"]',
      );
      if (!personCard) {
        throw new Error("Person search card not found");
      }

      fireEvent.click(personCard); // select
      fireEvent.click(personCard); // deselect (goes back in history)
      await waitFor(() => {
        expect(personCard.classList.contains("deselecting")).toBe(true);
      });

      fireEvent.click(personCard); // re-select
      expect(personCard.classList.contains("selected")).toBe(true);
      expect(personCard.classList.contains("deselecting")).toBe(false);
    });
  });

  describe("When a new search runs after a card was previously deselected", () => {
    it("Should clear the deselect tracking so a re-rendered card with a matching id does not animate", async () => {
      const { container } = renderApp();
      submitSearch("1");

      const personText = await screen.findByText("Example Smith");
      const personCard = personText.closest<HTMLDivElement>(
        '[data-testid="search-card"]',
      );
      if (!personCard) {
        throw new Error("Person search card not found");
      }
      fireEvent.click(personCard); // select
      fireEvent.click(personCard); // deselect (goes back in history)
      await waitFor(() => {
        expect(personCard.classList.contains("deselecting")).toBe(true);
      });

      submitSearch("1");
      await screen.findByText("Example Smith");
      const deselectingCards = container.querySelectorAll(
        ".result-card.deselecting",
      );
      expect(deselectingCards.length).toBe(0);
    });
  });
});
