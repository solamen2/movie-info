import { useSyncExternalStore } from "react";

// Whether the user is logged in, as far as the app knows:
// - "unknown" until the backend has been asked (see checkSession);
// - "loggedIn";
// - "notLoggedIn": the backend says there is no login, or that it has
//   expired. The login page then returns to the page that was asked for;
// - "loggedOut": the user logged out with the Logout button, after which the
//   login page starts afresh.
export type Session = "unknown" | "loggedIn" | "notLoggedIn" | "loggedOut";

let session: Session = "unknown";
const listeners = new Set<() => void>();

function getSession(): Session {
  return session;
}

function subscribe(onChange: () => void) {
  listeners.add(onChange);
  return () => {
    listeners.delete(onChange);
  };
}

export function setSession(newSession: Session) {
  session = newSession;
  for (const onChange of listeners) {
    onChange();
  }
}

// The login state, for as long as the component is shown. It is kept here
// rather than in a component because what changes it is spread all over the
// app: the login page, the Logout button, and every call to the backend (see
// fetchApi).
export function useSession(): Session {
  return useSyncExternalStore(subscribe, getSession);
}

let checking = false;

// Asks the backend whether the browser has a login (the login cookie itself
// can't be read from here), once, when the app loads. Anything but a yes
// counts as a no: with the backend unreachable, the login page is where the
// user finds that out.
export async function checkSession(): Promise<void> {
  if (getSession() !== "unknown" || checking) return;
  checking = true;
  let loggedIn = false;
  try {
    loggedIn = (await fetch("/api/session")).ok;
  } catch {
    // Not reached at all
  }
  checking = false;
  // Unless a login or logout got there first
  if (getSession() === "unknown") {
    setSession(loggedIn ? "loggedIn" : "notLoggedIn");
  }
}

// fetch() for the backend's data. A 401 answer to any such call means that
// the login has expired (or was ended elsewhere), which sends the user to the
// login page (see RequireLogin in AppRoutes).
export async function fetchApi(
  url: string,
  options?: RequestInit,
): Promise<Response> {
  const response = await fetch(url, options);
  if (response.status === 401) {
    setSession("notLoggedIn");
  }
  return response;
}
