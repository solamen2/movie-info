import { useEffect, useRef } from "react";
import { Routes, Route, Navigate, Outlet, useLocation } from "react-router-dom";

import AspectRatioReference from "./aspectratio/AspectRatioReference";
import ImdbLists from "./imdb/ImdbLists";
import OscarsByYear from "./oscars/OscarsByYear";
import { PageErrorBoundary } from "./shared/ErrorBoundary";
import Footer from "./shared/Footer";
import HistoryNav from "./shared/HistoryNav";
import NotFound from "./shared/NotFound";
import SuggestionSearch from "./suggestion/SuggestionSearch";
import LoginUser from "./user/LoginUser";
import RegisterUser from "./user/RegisterUser";
import { checkSession, useSession } from "./user/session";
import { loginPath } from "./utilities/utilities";

// Which of the app's pages a URL shows. The search page's panels have URLs
// of their own, but open within the search page.
function pageOf(pathname: string): string {
  return /^\/(search|movie|tvseries|person)(\/|$)/.test(pathname)
    ? "/search"
    : pathname;
}

// Wraps the pages that need a login, which is all of them but the login and
// register pages. Without a login, the login page is shown instead, and
// returns here afterwards (see loginPath); that also covers a login that
// expires while the app is in use (see fetchApi). Until the backend has said
// whether there is a login, nothing is shown, so that neither a page nor the
// login page flashes by on the way to the other.
function RequireLogin() {
  const session = useSession();
  const location = useLocation();

  if (session === "unknown") return null;
  if (session === "loggedOut") return <Navigate to="/login" replace />;
  if (session === "notLoggedIn") {
    return (
      <Navigate to={loginPath(location.pathname + location.search)} replace />
    );
  }
  return <Outlet />;
}

function AppRoutes() {
  const location = useLocation();
  const page = pageOf(location.pathname);
  const mainRef = useRef<HTMLElement>(null);
  const shownPage = useRef(page);

  // Going to another page moves the keyboard focus to the start of that
  // page's content: otherwise it stays where it was (on a link in the footer,
  // say, below everything new), or is lost along with what had it, and a
  // screen reader never learns that the page changed. Within a page, focus
  // is left alone (see ExpandableCard for the panels).
  useEffect(() => {
    if (shownPage.current !== page) {
      shownPage.current = page;
      mainRef.current?.focus({ preventScroll: true });
    }
  }, [page]);

  // Asks the backend whether the user is logged in, once, as the app loads
  useEffect(() => {
    void checkSession();
  }, []);

  return (
    <>
      <HistoryNav />
      <main ref={mainRef} tabIndex={-1}>
        <PageErrorBoundary resetKey={location.key}>
          <Routes>
            <Route path="/login" element={<LoginUser />} />
            <Route path="/register" element={<RegisterUser />} />
            <Route element={<RequireLogin />}>
              {/* The app's address by itself leads to the search */}
              <Route path="/" element={<Navigate to="/search" replace />} />
              <Route path="/search" element={<SuggestionSearch />} />
              <Route
                path="/movie/:itemId"
                element={<SuggestionSearch panelKind="movie" />}
              />
              <Route
                path="/tvseries/:itemId"
                element={<SuggestionSearch panelKind="tvseries" />}
              />
              <Route
                path="/person/:itemId"
                element={<SuggestionSearch panelKind="person" />}
              />
              <Route path="/oscars" element={<OscarsByYear />} />
              <Route path="/imdb-lists" element={<ImdbLists />} />
              <Route path="/aspect-ratios" element={<AspectRatioReference />} />
              <Route path="*" element={<NotFound />} />
            </Route>
          </Routes>
        </PageErrorBoundary>
      </main>
      <Footer />
    </>
  );
}

export default AppRoutes;
