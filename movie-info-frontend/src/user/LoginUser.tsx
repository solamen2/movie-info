import { useActionState, useState } from "react";
import { useNavigate } from "react-router-dom";

import { usePageTitle } from "../utilities/pageTitle";
import {
  describeFailedRequest,
  describeFailedResponse,
  getErrorResponseMessage,
} from "../utilities/utilities";

function LoginUser() {
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const navigate = useNavigate();
  // The form's action: logs in, and answers with what went wrong ("" when
  // nothing did), which is shown until the next attempt has its own answer
  const [error, login] = useActionState(handleLogin, "");

  usePageTitle("Login");

  async function handleLogin(): Promise<string> {
    try {
      const response = await fetch("/api/login?useCookies=true", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ email, password }),
      });

      if (response.ok) {
        await navigate("/search");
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
      // Not about the credentials: the backend is down (a proxy in front of
      // it answers 502 or 503), failing (500), or is turning requests away
      return `${await describeFailedResponse("Login", response)} Login failed due to a server error, not the credentials. Please try again later.`;
    } catch (loginError) {
      return describeFailedRequest("Login", loginError);
    }
  }

  return (
    <div className="auth-page">
      <h1>Login</h1>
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
          <button id="login" type="submit">
            Login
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
