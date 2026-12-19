import { useState } from "react";
import { Link } from "react-router-dom";

import { setSession, useSession } from "../user/session";
import {
  describeFailedRequest,
  describeFailedResponse,
} from "../utilities/utilities";
import ThemeToggle from "./ThemeToggle";

import "./footer.css";

// Shown at the bottom of every page once logged in: links to the app's
// pages, the theme toggle, the logout button, and the credits the data's
// sources ask for. The login and register pages are the only pages seen
// while logged out (see RequireLogin in AppRoutes), and those have no footer,
// since everything in it needs a logged in user.
function Footer() {
  const session = useSession();
  const [error, setError] = useState("");
  if (session !== "loggedIn") {
    return null;
  }

  async function handleLogout() {
    try {
      const response = await fetch("/api/logout", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({}),
      });

      // A login that had already expired (401) is as good as logged out
      if (response.ok || response.status === 401) {
        // Leads to the login page (see RequireLogin in AppRoutes)
        setSession("loggedOut");
      } else {
        setError(
          `${await describeFailedResponse("Logout", response)} You are still logged in. Please try again.`,
        );
      }
    } catch (logoutError) {
      setError(describeFailedRequest("Logout", logoutError));
    }
  }

  return (
    <footer className="app-footer">
      <hr className="app-footer-separator" />
      <nav className="app-footer-links" aria-label="Footer">
        <Link to="/search">Search</Link>
        <Link to="/oscars">Oscars</Link>
        <Link to="/imdb-lists">IMDB Lists</Link>
        <Link to="/aspect-ratios">Aspect Ratios</Link>
        <ThemeToggle />
        <button className="logout-button" onClick={handleLogout}>
          Logout
        </button>
      </nav>
      {error && (
        <p className="error-message" role="alert">
          {error}
        </p>
      )}
      <p className="app-footer-credits">
        This product uses the TMDB API but is not endorsed or certified by TMDB.
        Watch provider data by{" "}
        <a href="https://www.justwatch.com/" target="_blank" rel="noopener">
          JustWatch
        </a>
      </p>
    </footer>
  );
}

export default Footer;
