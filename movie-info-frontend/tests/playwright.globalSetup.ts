import { type FullConfig } from "@playwright/test";

// How long the site gets to answer before the run is called off. A site that
// was just deployed, or whose machine had been stopped for lack of traffic,
// needs a little while to start.
const ATTEMPTS = 6;
const ATTEMPT_TIMEOUT_MS = 10_000;
const PAUSE_MS = 5_000;

// Runs once, before any test: checks that the site under test answers at all.
// Every test starts by loading its login page, so with the site down each of
// them would otherwise wait out its timeout, retries included (which once
// took a run on CI close to two hours to fail).
export default async function globalSetup(config: FullConfig) {
  const baseURL = config.projects[0]?.use.baseURL;
  if (!baseURL) {
    throw new Error(
      "No base URL to test against: set E2E_TEST_BASE_URL (on CI) or E2E_TEST_LOCAL_BASE_URL.",
    );
  }

  let lastFailure = "";
  for (let attempt = 1; attempt <= ATTEMPTS; attempt++) {
    try {
      // oxlint-disable-next-line no-await-in-loop -- one attempt after the other, on purpose
      const response = await fetch(baseURL, {
        signal: AbortSignal.timeout(ATTEMPT_TIMEOUT_MS),
      });
      if (response.ok) return;
      lastFailure = `it answered ${String(response.status)}`;
    } catch (error) {
      lastFailure = error instanceof Error ? error.message : String(error);
    }
    if (attempt < ATTEMPTS) {
      // oxlint-disable-next-line no-await-in-loop -- the pause between attempts
      await new Promise((resolve) => setTimeout(resolve, PAUSE_MS));
    }
  }
  throw new Error(
    `The site under test (${baseURL}) could not be reached after ${String(ATTEMPTS)} attempts: ${lastFailure}. No tests were run.`,
  );
}
