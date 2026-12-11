import { fireEvent, render, screen } from "@testing-library/react";
import { http, HttpResponse } from "msw";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { describe, expect, it } from "vitest";

import { server } from "../../tests/mocks/node";
import LoginUser from "./LoginUser";

// screen.logTestingPlaygroundURL();
describe("LoginUser", () => {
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
  });
  describe("When the login page is shown", () => {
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
