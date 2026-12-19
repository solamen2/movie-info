import { StrictMode } from "react";
import { createRoot } from "react-dom/client";

import "./index.css";
import App from "./App.tsx";
import { repaintAfterHistoryMoves } from "./utilities/homeScreenRepaint";
import {
  applyTheme,
  getStoredTheme,
  onThemeChangedElsewhere,
} from "./utilities/theme";

async function enableMocking() {
  if (
    import.meta.env.DEV &&
    import.meta.env.VITE_USE_MOCK_HTTP_CALLS === "true"
  ) {
    const { worker } = await import("../tests/mocks/browser");

    // `worker.start()` returns a Promise that resolves
    // once the Service Worker is up and ready to intercept requests.
    return worker.start();
  }
  return undefined;
}

repaintAfterHistoryMoves();

// On every page, the ones without the footer's theme toggle included
applyTheme(getStoredTheme());
onThemeChangedElsewhere(applyTheme);

await enableMocking();

const root = document.getElementById("root");
if (!root) {
  throw new Error('index.html has no element with the id "root".');
}

createRoot(root).render(
  <StrictMode>
    <App />
  </StrictMode>,
);
