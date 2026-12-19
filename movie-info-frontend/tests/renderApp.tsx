import {
  act,
  fireEvent,
  render,
  screen,
  waitFor,
  within,
} from "@testing-library/react";
import { createMemoryRouter, RouterProvider } from "react-router-dom";
import { expect } from "vitest";

import AppRoutes from "../src/AppRoutes";
import { type Session, setSession } from "../src/user/session";

export type AppRouter = ReturnType<typeof createMemoryRouter>;

// Mounts the real app routes in an in-memory router so component tests can
// start at any URL, read the URL the app navigated to, and drive the history
// like the browser's back / forward buttons. The user is logged in, as nearly
// every test needs, unless the test says otherwise: "unknown" is what the app
// itself starts with, and has it ask /api/session.
export function renderApp(
  initialEntry = "/search",
  session: Session = "loggedIn",
) {
  setSession(session);
  const router = createMemoryRouter([{ path: "*", element: <AppRoutes /> }], {
    initialEntries: [initialEntry],
  });
  const utils = render(<RouterProvider router={router} />);
  return {
    ...utils,
    router,
    currentUrl: () =>
      router.state.location.pathname + router.state.location.search,
    goBack: () => act(() => router.navigate(-1)),
    goForward: () => act(() => router.navigate(1)),
  };
}

// Resolves once a search has put exactly this many result cards on the page
// (the page itself only says anything about the number when it is zero).
export async function findResultCards(count: number): Promise<Element[]> {
  await waitFor(() => {
    expect(
      document.querySelectorAll('[data-testid="search-card"]:not(.stand-in)'),
    ).toHaveLength(count);
  });
  return [
    ...document.querySelectorAll('[data-testid="search-card"]:not(.stand-in)'),
  ];
}

// Types a query into the search box and submits it with the Search button.
// Returns the search box.
export function submitSearch(text: string): HTMLElement {
  const searchQueryInput = screen.getByRole("searchbox", {
    name: "Search movies, people, and TV shows",
  });
  fireEvent.change(searchQueryInput, { target: { value: text } });
  fireEvent.click(screen.getByRole("button", { name: "Search" }));
  return searchQueryInput;
}

// Resolves to the search result card with the given text in it.
export async function findSearchCard(name: string): Promise<HTMLDivElement> {
  const text = await screen.findByText(name);
  const card = text.closest<HTMLDivElement>('[data-testid="search-card"]');
  if (!card) {
    throw new Error(`Search card for ${name} not found`);
  }
  return card;
}

// The card with the given text (a person or a credit) inside a panel.
export function findPanelCard(
  panel: HTMLElement,
  testId: string,
  text: string,
): HTMLElement {
  const card = within(panel)
    .getAllByTestId(testId)
    .find((c) => c.textContent.includes(text));
  if (!card) {
    throw new Error(`${testId} containing ${text} not found`);
  }
  return card;
}
