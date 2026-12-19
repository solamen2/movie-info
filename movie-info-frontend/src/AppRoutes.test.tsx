import { fireEvent, screen, waitFor } from "@testing-library/react";
import { delay, http, HttpResponse } from "msw";
import { describe, expect, it } from "vitest";

import { server } from "../tests/mocks/node";
import { findResultCards, renderApp } from "../tests/renderApp";

// What the backend answers when asked who is logged in
function sessionAnswer(loggedIn: boolean) {
  return http.get("/api/session", () =>
    loggedIn
      ? HttpResponse.json({ email: "test@example.com" })
      : new HttpResponse(null, { status: 401 }),
  );
}

// Waits for the login form first: the address changes a moment before the
// page does
async function logIn() {
  fireEvent.change(await screen.findByLabelText("Email"), {
    target: { value: "test@example.com" },
  });
  fireEvent.change(screen.getByLabelText("Password"), {
    target: { value: "Pass123!@#" },
  });
  fireEvent.click(screen.getByRole("button", { name: "Login" }));
}

describe("AppRoutes", () => {
  describe("When the app is opened without a login", () => {
    it("Should show the login page in place of the page asked for, and that page after logging in, with no way back to the login form", async () => {
      server.use(sessionAnswer(false));
      const { currentUrl, router } = renderApp("/oscars", "unknown");

      await waitFor(() => {
        expect(currentUrl()).toBe("/login?returnTo=%2Foscars");
      });
      expect(router.state.historyAction).toBe("REPLACE");
      expect(document.querySelector("footer")).toBeNull();

      await logIn();
      expect(await screen.findByTestId("oscars-page")).toBeInTheDocument();
      expect(currentUrl()).toBe("/oscars");
      expect(router.state.historyAction).toBe("REPLACE");
      expect(document.querySelector("footer")).not.toBeNull();
    });

    it("Should keep the whole address of the page asked for, an open panel and its search included", async () => {
      server.use(sessionAnswer(false));
      const { currentUrl } = renderApp("/movie/tt0000001?q=1", "unknown");

      await waitFor(() => {
        expect(currentUrl()).toBe(
          "/login?returnTo=%2Fmovie%2Ftt0000001%3Fq%3D1",
        );
      });

      await logIn();
      expect(await screen.findByTestId("movie-panel")).toBeInTheDocument();
      expect(currentUrl()).toBe("/movie/tt0000001?q=1");
    });

    it("Should show the login page for the app's own address, and the search after logging in", async () => {
      server.use(sessionAnswer(false));
      const { currentUrl } = renderApp("/", "unknown");

      await waitFor(() => {
        expect(currentUrl()).toBe("/login");
      });

      await logIn();
      await waitFor(() => {
        expect(currentUrl()).toBe("/search");
      });
    });

    it("Should show the login page for an address that is no page of the app too", async () => {
      server.use(sessionAnswer(false));
      const { currentUrl } = renderApp("/nonsense", "unknown");

      await waitFor(() => {
        expect(currentUrl()).toBe("/login?returnTo=%2Fnonsense");
      });
      expect(screen.getByRole("button", { name: "Login" })).toBeInTheDocument();
    });

    it("Should count a backend that can't be reached as no login", async () => {
      server.use(http.get("/api/session", () => HttpResponse.error()));
      const { currentUrl } = renderApp("/search", "unknown");

      await waitFor(() => {
        expect(currentUrl()).toBe("/login?returnTo=%2Fsearch");
      });
    });
  });

  describe("When the app is opened with a login", () => {
    it.each([
      ["/", "/search"],
      ["/login", "/search"],
      ["/login?returnTo=%2Fimdb-lists", "/imdb-lists"],
    ])("Should go on from %s to %s", async (url, expectedUrl) => {
      server.use(sessionAnswer(true));
      const { currentUrl, router } = renderApp(url, "unknown");

      await waitFor(() => {
        expect(currentUrl()).toBe(expectedUrl);
      });
      expect(router.state.historyAction).toBe("REPLACE");
      expect(screen.queryByRole("button", { name: "Login" })).toBeNull();
    });

    it("Should stay on the page asked for", async () => {
      server.use(sessionAnswer(true));
      const { currentUrl } = renderApp("/imdb-lists", "unknown");

      expect(await screen.findByTestId("imdb-lists-page")).toBeInTheDocument();
      expect(currentUrl()).toBe("/imdb-lists");
    });
  });

  describe("While it is not yet known whether there is a login", () => {
    it.each(["/search", "/login"])(
      "Should show neither the page nor the login form nor the footer at %s",
      async (url) => {
        server.use(
          http.get("/api/session", async () => {
            await delay(50);
            return HttpResponse.json({ email: "test@example.com" });
          }),
        );
        renderApp(url, "unknown");

        expect(screen.getByRole("main")).toBeEmptyDOMElement();
        expect(document.querySelector("footer")).toBeNull();

        expect(await screen.findByRole("searchbox")).toBeInTheDocument();
        expect(document.querySelector("footer")).not.toBeNull();
      },
    );
  });

  describe("When the login expires while the app is in use", () => {
    it("Should go to the login page when a search is answered with 401, and back to the search after logging in", async () => {
      server.use(
        http.get("/api/search", () => new HttpResponse(null, { status: 401 }), {
          once: true,
        }),
      );
      const { currentUrl } = renderApp("/search?q=1");

      await waitFor(() => {
        expect(currentUrl()).toBe("/login?returnTo=%2Fsearch%3Fq%3D1");
      });
      expect(document.querySelector("footer")).toBeNull();

      await logIn();
      await findResultCards(8);
      expect(currentUrl()).toBe("/search?q=1");
    });

    it("Should go to the login page when a panel's data is answered with 401", async () => {
      server.use(
        http.get("/api/movie", () => new HttpResponse(null, { status: 401 })),
      );
      const { currentUrl } = renderApp("/movie/tt0000001");

      await waitFor(() => {
        expect(currentUrl()).toBe("/login?returnTo=%2Fmovie%2Ftt0000001");
      });
    });
  });
});
