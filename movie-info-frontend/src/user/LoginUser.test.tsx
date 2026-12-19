import { fireEvent, render, screen } from "@testing-library/react";
import { delay, http, HttpResponse } from "msw";
import { MemoryRouter, Route, Routes, useLocation } from "react-router-dom";
import { beforeEach, describe, expect, it } from "vitest";

import { server } from "../../tests/mocks/node";
import LoginUser from "./LoginUser";
import { setSession } from "./session";

// Stands in for the rest of the app: says which page a login led to
function CurrentPage() {
  const location = useLocation();
  return <p>Now at {location.pathname + location.search}</p>;
}

// Opens the login page at the given URL and logs in. Resolves to the page
// that led to.
async function pageAfterLogin(loginUrl: string): Promise<string | null> {
  render(
    <MemoryRouter initialEntries={[loginUrl]}>
      <Routes>
        <Route path="/login" element={<LoginUser />} />
        <Route path="*" element={<CurrentPage />} />
      </Routes>
    </MemoryRouter>,
  );
  fireEvent.change(screen.getByLabelText("Email"), {
    target: { value: "test@example.com" },
  });
  fireEvent.change(screen.getByLabelText("Password"), {
    target: { value: "Pass123!@#" },
  });
  fireEvent.click(screen.getByRole("button", { name: "Login" }));
  return (await screen.findByText(/^Now at/)).textContent;
}

async function loginError(): Promise<string | null> {
  render(
    <MemoryRouter>
      <LoginUser />
    </MemoryRouter>,
  );
  fireEvent.change(screen.getByLabelText("Email"), {
    target: { value: "test@example.com" },
  });
  fireEvent.change(screen.getByLabelText("Password"), {
    target: { value: "Pass123!@#" },
  });
  fireEvent.click(screen.getByRole("button", { name: "Login" }));
  return (await screen.findByRole("alert")).textContent;
}

// screen.logTestingPlaygroundURL();
describe("LoginUser", () => {
  // The login page as someone without a login sees it (see the tests of
  // AppRoutes for the rest)
  beforeEach(() => {
    setSession("notLoggedIn");
  });

  describe("When using good login info", () => {
    it("Should log in user successfully", async () => {
      render(
        <MemoryRouter initialEntries={["/login"]}>
          <Routes>
            <Route path="/login" element={<LoginUser />} />
            <Route path="/search" element={<p>Next page</p>} />
          </Routes>
        </MemoryRouter>,
      ); // MemoryRouter required to use navigate()
      const email = screen.getByLabelText("Email");
      fireEvent.change(email, { target: { value: "test@example.com" } });
      const password = screen.getByLabelText("Password");
      fireEvent.change(password, { target: { value: "Pass123!@#" } });
      const loginButton = screen.getByRole("button", { name: "Login" });
      fireEvent.click(loginButton);

      // Success sends the user on to /search
      expect(await screen.findByText("Next page")).toBeInTheDocument();
    });

    it("Should go on to the page that was asked for before the login", async () => {
      expect(
        await pageAfterLogin("/login?returnTo=%2Fmovie%2Ftt0000001%3Fq%3D1"),
      ).toBe("Now at /movie/tt0000001?q=1");
    });

    it.each([
      ["another site's address", "https%3A%2F%2Fexample.com%2F"],
      ["an address without its scheme", "%2F%2Fexample.com"],
      ["the same with a backslash", "%2F%5Cexample.com"],
      ["a script", "javascript%3Aalert(1)"],
      ["the login page itself", "%2Flogin%3FreturnTo%3D%252Fsearch"],
    ])(
      "Should go on to the search instead when asked to return to %s",
      async (_, returnTo) => {
        expect(await pageAfterLogin(`/login?returnTo=${returnTo}`)).toBe(
          "Now at /search",
        );
      },
    );

    it("Should say that it is logging in, and not take a second click, until the backend has answered", async () => {
      server.use(
        http.post("/api/login", async () => {
          await delay(100);
          return HttpResponse.json({});
        }),
      );
      render(
        <MemoryRouter initialEntries={["/login"]}>
          <Routes>
            <Route path="/login" element={<LoginUser />} />
            <Route path="/search" element={<p>Next page</p>} />
          </Routes>
        </MemoryRouter>,
      );
      fireEvent.change(screen.getByLabelText("Email"), {
        target: { value: "test@example.com" },
      });
      fireEvent.change(screen.getByLabelText("Password"), {
        target: { value: "Pass123!@#" },
      });
      fireEvent.click(screen.getByRole("button", { name: "Login" }));

      expect(
        await screen.findByRole("button", { name: "Logging in…" }),
      ).toBeDisabled();
      expect(await screen.findByText("Next page")).toBeInTheDocument();
    });
  });
  describe("When the login page is shown", () => {
    it("Should say what the app is, and where to find the demo account, without naming it", () => {
      render(
        <MemoryRouter>
          <LoginUser />
        </MemoryRouter>,
      );

      expect(
        screen.getByText(
          "Movie Info: search movies, TV shows and people, with ratings, cast, Oscars and where to watch.",
        ),
      ).toBeInTheDocument();
      const readme = screen.getByRole("link", { name: "README on GitHub" });
      expect(readme.parentElement?.textContent).toBe(
        "Demo credentials are in the project's README on GitHub.",
      );
      expect(readme).toHaveAttribute(
        "href",
        "https://github.com/solamen2/movie-info#using-the-app",
      );
      expect(readme).toHaveAttribute("target", "_blank");
    });

    it("Should show nothing until it is known whether the user is logged in already", () => {
      setSession("unknown");
      const { container } = render(
        <MemoryRouter>
          <LoginUser />
        </MemoryRouter>,
      );

      expect(container).toBeEmptyDOMElement();
    });

    it("Should credit the sources of the app's data, each linking to its site", () => {
      render(
        <MemoryRouter>
          <LoginUser />
        </MemoryRouter>,
      );
      const credits = screen.getByText(/^Uses data from:/);

      expect(
        [...credits.querySelectorAll("a")].map((a) => [
          a.querySelector("img")?.alt ?? a.textContent,
          a.href,
        ]),
      ).toEqual([
        ["IMDb", "https://www.imdb.com/"],
        ["TMDB", "https://www.themoviedb.org/"],
        ["OMDb API", "https://www.omdbapi.com/"],
        ["Wikipedia", "https://www.wikipedia.org/"],
        ["Wikidata", "https://www.wikidata.org/"],
        ["U.S. Bureau of Labor Statistics", "https://www.bls.gov/"],
      ]);
    });
  });
  describe("When using a bad username for login", () => {
    it("Should show error 'Login failed. Please check your credentials and try again.'", async () => {
      render(
        <MemoryRouter>
          <LoginUser />
        </MemoryRouter>,
      );
      const email = screen.getByLabelText("Email");
      fireEvent.change(email, { target: { value: "error" } });
      const password = screen.getByLabelText("Password");
      fireEvent.change(password, { target: { value: "error" } });
      const loginButton = screen.getByRole("button", { name: "Login" });
      fireEvent.click(loginButton);
      const loginFailed = await screen.findByText(
        "Login failed. Please check your credentials and try again.",
      );
      expect(loginFailed).toBeInTheDocument();
    });
  });
  describe("When the login fails for a reason other than the credentials", () => {
    it("Should say the account is locked after too many failed attempts", async () => {
      server.use(
        http.post("/api/login", () =>
          HttpResponse.json(
            { title: "Unauthorized", status: 401, detail: "LockedOut" },
            { status: 401 },
          ),
        ),
      );

      expect(await loginError()).toBe(
        "Login failed because of too many failed attempts. Please wait a few minutes and try again.",
      );
    });

    it("Should blame the server, not the credentials, when the backend is down", async () => {
      server.use(
        http.post(
          "/api/login",
          () =>
            new HttpResponse("<html><body>Bad Gateway</body></html>", {
              status: 502,
              headers: { "Content-Type": "text/html" },
            }),
        ),
      );

      expect(await loginError()).toBe(
        "Login failed with status 502. Login failed due to a server error, not the credentials. Please try again later.",
      );
    });

    it("Should say the server could not be reached when the request itself fails", async () => {
      server.use(http.post("/api/login", () => HttpResponse.error()));

      expect(await loginError()).toBe(
        "Login failed because the server could not be reached. Please check your connection and try again.",
      );
    });
  });
});
