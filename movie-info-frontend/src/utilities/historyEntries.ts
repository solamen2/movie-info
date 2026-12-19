// The part of the browser's Navigation API used here (not yet in
// TypeScript's own DOM types). Browsers without it have no way to tell
// whether there is anywhere to go back to.
interface HistoryEntries extends EventTarget {
  canGoBack: boolean;
}

function historyEntries(): HistoryEntries | undefined {
  return (window as { navigation?: HistoryEntries }).navigation;
}

export function subscribeToHistory(onChange: () => void) {
  const entries = historyEntries();
  entries?.addEventListener("currententrychange", onChange);
  return () => {
    entries?.removeEventListener("currententrychange", onChange);
  };
}

// Whether the tab's history has a page of the app before the current one.
// (The browser only counts this site's pages: what was open in the tab before
// the app is not among them.) Going back counts as possible when the browser
// can't tell.
export function canGoBack(): boolean {
  return historyEntries()?.canGoBack ?? true;
}
