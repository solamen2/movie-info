import { useActionState, useState } from "react";
import { Navigate, useNavigate, useSearchParams } from "react-router-dom";

import { usePageTitle } from "../utilities/pageTitle";
import {
  describeFailedRequest,
  describeFailedResponse,
  getErrorResponseMessage,
  getReturnPath,
} from "../utilities/utilities";
import { setSession, useSession } from "./session";

function LoginUser() {
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const session = useSession();
  // The form's action: logs in, and answers with what went wrong ("" when
  // nothing did), which is shown until the next attempt has its own answer.
  // The backend can take several seconds to answer when it has to start up
  // first, hence `loggingIn`.
  const [error, login, loggingIn] = useActionState(handleLogin, "");

  usePageTitle("Login");

  async function handleLogin(): Promise<string> {
    try {
      const response = await fetch("/api/login?useCookies=true", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ email, password }),
      });

      if (response.ok) {
        // Leads on to the app (see below)
        setSession("loggedIn");
        return "";
      }
      if (response.status === 400 || response.status === 401) {
        // The backend answers 401 with a reason: "Failed" for a wrong email
        // or password (it doesn't say which), "LockedOut" after too many of
        // those in a row.
        return (await getErrorResponseMessage(response)) === "LockedOut"
          ? "Login failed because of too many failed attempts. Please wait a few minutes and try again."
          : "Login failed. Please check your credentials and try again.";
      }
      if (response.status === 429) {
        // Too many logins in a short time: the description says so, and
        // what to do, by itself
        return await describeFailedResponse("Login", response);
      }
      // Not about the credentials: the backend is down (a proxy in front of
      // it answers 502 or 503) or failing (500)
      return `${await describeFailedResponse("Login", response)} Login failed due to a server error, not the credentials. Please try again later.`;
    } catch (loginError) {
      return describeFailedRequest("Login", loginError);
    }
  }

  // Nothing until the backend has said whether there is a login already, so
  // that the form doesn't flash by for someone who has one
  if (session === "unknown") return null;
  // With a login (just made, or still there from an earlier visit), the login
  // page gives way to the page that was asked for (see RequireLogin in
  // AppRoutes), or to the search. It leaves no history entry behind, so that
  // going back does not land on the login form again.
  if (session === "loggedIn") {
    return (
      <Navigate
        to={getReturnPath(searchParams.get("returnTo")) ?? "/search"}
        replace
      />
    );
  }

  return (
    <div className="auth-page">
      <h1>Login</h1>
      <p className="auth-intro">
        Movie Info: search movies, TV shows and people, with ratings, cast,
        Oscars and where to watch.
      </p>
      <p className="auth-intro">
        Demo credentials are in the project's{" "}
        <a
          href="https://github.com/solamen2/movie-info#using-the-app"
          target="_blank"
          rel="noopener"
        >
          README on GitHub
        </a>
        .
      </p>
      <form action={login}>
        <div className="form-field">
          <label htmlFor="email">Email</label>
          <input
            id="email"
            type="text"
            autoComplete="username"
            inputMode="email"
            autoCapitalize="none"
            spellCheck={false}
            value={email}
            onChange={(e) => {
              setEmail(e.target.value);
            }}
            required
          />
        </div>
        <div className="form-field">
          <label htmlFor="password">Password</label>
          <input
            id="password"
            type="password"
            autoComplete="current-password"
            value={password}
            onChange={(e) => {
              setPassword(e.target.value);
            }}
            required
          />
        </div>
        {error && (
          <p className="error-message" role="alert">
            {error}
          </p>
        )}
        <div className="form-actions">
          <button id="login" type="submit" disabled={loggingIn}>
            {loggingIn ? "Logging in…" : "Login"}
          </button>
          {import.meta.env.DEV && (
            <button type="button" onClick={() => navigate("/register")}>
              Register
            </button>
          )}
        </div>
      </form>
      <p className="data-credits">
        Uses data from:
        <a href="https://www.imdb.com/" target="_blank" rel="noopener">
          <img src="/imdb-logo.svg" alt="IMDb" />
        </a>
        <a href="https://www.themoviedb.org/" target="_blank" rel="noopener">
          <img src="/tmdb-logo.svg" alt="TMDB" />
        </a>
        {/* OMDB has no logo of its own */}
        <a href="https://www.omdbapi.com/" target="_blank" rel="noopener">
          OMDb API
        </a>
        <a href="https://www.wikipedia.org/" target="_blank" rel="noopener">
          <img src="/wikipedia-logo.svg" alt="Wikipedia" />
        </a>
        <a href="https://www.wikidata.org/" target="_blank" rel="noopener">
          <img src="/wikidata-logo.svg" alt="Wikidata" />
        </a>
        <a href="https://www.bls.gov/" target="_blank" rel="noopener">
          <img src="/bls-logo.svg" alt="U.S. Bureau of Labor Statistics" />
        </a>
      </p>
    </div>
  );
}

export default LoginUser;
