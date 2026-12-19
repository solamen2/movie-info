import { Link } from "react-router-dom";

import { usePageTitle } from "../utilities/pageTitle";

import "./shared.css";

// What an address that is none of the app's pages shows (a mistyped or
// outdated link).
function NotFound() {
  usePageTitle("Page not found");

  return (
    <div className="reference-page" data-testid="not-found-page">
      <h1>Page not found</h1>
      <p>
        There is no page at this address. <Link to="/search">Search</Link> for a
        movie, TV show or person instead.
      </p>
    </div>
  );
}

export default NotFound;
