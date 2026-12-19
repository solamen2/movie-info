import { beforeAll, afterEach, afterAll } from "vitest";

import { clearInflationDataCache } from "../src/movie/useInflationData.ts";
import { clearDetailDataCache } from "../src/shared/useDetailData.ts";
import { setSession } from "../src/user/session.ts";
import { server } from "./mocks/node.ts";
import "@testing-library/jest-dom/vitest";

beforeAll(() => {
  server.listen({ onUnhandledFrame: "error" });
});
afterEach(() => {
  server.resetHandlers();
  // Tests mock different responses for the same URL
  clearDetailDataCache();
  clearInflationDataCache();
  // Tests log in and out, and each starts without the app knowing which
  setSession("unknown");
});
afterAll(() => {
  server.close();
});

// jsdom doesn't implement scrolling, and would log an error for every call.
// Opening a panel from a card inside another panel scrolls to the top of the
// page (see useOpenDetail).
window.scrollTo = () => undefined;

// Node has a localStorage global of its own, which is undefined unless Node
// is started with a file to keep it in, and which hides jsdom's. Tests get
// jsdom's, as the app does in a browser (the theme is saved there, see
// utilities/theme.ts).
// oxlint-disable-next-line typescript/no-unsafe-type-assertion -- Vitest's jsdom environment puts this global there without declaring it
const { jsdom } = globalThis as unknown as {
  jsdom: { window: { localStorage: Storage } };
};
Object.defineProperty(globalThis, "localStorage", {
  value: jsdom.window.localStorage,
  configurable: true,
});

// jsdom has no media queries: none ever matches, which makes the tests' screen
// a wide one (the search box's hint depends on it, see SuggestionSearch).
window.matchMedia = (query: string) =>
  // oxlint-disable-next-line typescript/no-unsafe-type-assertion -- a test double with only what the app uses of a MediaQueryList
  ({
    matches: false,
    media: query,
    addEventListener: () => undefined,
    removeEventListener: () => undefined,
  }) as unknown as MediaQueryList;
