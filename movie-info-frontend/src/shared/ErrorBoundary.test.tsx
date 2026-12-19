import { act, fireEvent, render, screen } from "@testing-library/react";
import { http, HttpResponse } from "msw";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import movieDataJson1 from "../../tests/mocks/data/movieData1.json" with { type: "json" };
import { server } from "../../tests/mocks/node";
import {
  findResultCards,
  findSearchCard,
  renderApp,
  submitSearch,
} from "../../tests/renderApp";
import { PanelErrorBoundary } from "./ErrorBoundary";

function Broken({ item }: { item: string }): never {
  throw new Error(`${item} can't be shown`);
}

describe("ErrorBoundary", () => {
  // React reports what a boundary catches on the console, which is expected
  // here
  beforeEach(() => {
    vi.spyOn(console, "error").mockImplementation(() => undefined);
  });
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it("Should show a message in place of a panel that throws, and the panel of another item again", () => {
    const { rerender } = render(
      <PanelErrorBoundary what="TV season" resetKey="95:1">
        <Broken item="Season 1" />
      </PanelErrorBoundary>,
    );
    expect(screen.getByRole("alert")).toHaveTextContent(
      "Something went wrong showing this TV season.",
    );

    rerender(
      <PanelErrorBoundary what="TV season" resetKey="95:2">
        <p>Season 2</p>
      </PanelErrorBoundary>,
    );
    expect(screen.getByText("Season 2")).toBeInTheDocument();
    expect(screen.queryByRole("alert")).toBeNull();
  });

  it("Should leave the search usable when a panel can't show what the backend sent", async () => {
    server.use(
      http.get("/api/movie", () =>
        HttpResponse.json({ ...movieDataJson1, cast: null }),
      ),
    );
    const { currentUrl, goBack } = renderApp();
    submitSearch("1");
    fireEvent.click(await findSearchCard("Example Movie"));

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "Something went wrong showing this movie.",
    );
    expect(currentUrl()).toBe("/movie/tt0000001?q=1");
    expect(screen.getByRole("searchbox")).toBeInTheDocument();
    expect(document.querySelector("footer")).not.toBeNull();

    await goBack();
    await findResultCards(8);
    expect(screen.queryByRole("alert")).toBeNull();
  });

  it("Should show a page of its own, with the footer, when a whole page throws, and the app again after going elsewhere", async () => {
    server.use(http.get("/api/aspectratios", () => HttpResponse.json([null])));
    const { currentUrl, router } = renderApp("/aspect-ratios");

    expect(
      await screen.findByRole("heading", { name: "Something went wrong" }),
    ).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Reload" })).toBeInTheDocument();
    expect(document.querySelector("footer")).not.toBeNull();

    fireEvent.click(screen.getByRole("link", { name: "Back to Search" }));
    expect(currentUrl()).toBe("/search");
    expect(screen.getByRole("searchbox")).toBeInTheDocument();

    await act(() => router.navigate("/imdb-lists"));
    expect(screen.getByTestId("imdb-lists-page")).toBeInTheDocument();
  });
});
