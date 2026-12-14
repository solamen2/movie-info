import { defineConfig, devices } from "@playwright/test";
// NOTE: This is only used for testing dev docker image locally
//import dotenv from "dotenv";
//dotenv.config({ path: "../../movie-info-secrets/dev.env" });

/**
 * See https://playwright.dev/docs/test-configuration.
 */
export default defineConfig({
  testDir: "./tests/e2e/",
  // This avoids running Vitest tests on accident
  testMatch: "*.spec.ts",
  /* Checks that the site answers before any test runs */
  globalSetup: "./tests/playwright.globalSetup.ts",
  /* Run tests in files in parallel */
  fullyParallel: true,
  /* Each step takes several times longer on CI's Linux WebKit ("Mobile Safari")
     than on a local machine, so up the default from 30 to 60 seconds */
  timeout: 60_000,
  /* Fail the build on CI if you accidentally left test.only in the source code. */
  forbidOnly: !!process.env.CI,
  /* Retry on CI only */
  retries: process.env.CI ? 2 : 0,
  /* On CI, give up on the whole run once this many tests have failed for good
     (retries included). Several tests failing at once is the site having gone
     down, or a deploy that broke everything, and each further test would only
     wait out its timeouts to say so again. */
  maxFailures: process.env.CI ? 3 : undefined,
  /* Opt out of parallel tests on CI. */
  workers: process.env.CI ? 1 : undefined,
  /* Reporter to use. See https://playwright.dev/docs/test-reporters */
  reporter: [["html"], ["list"]],
  /* Shared settings for all the projects below. See https://playwright.dev/docs/api/class-testoptions. */
  use: {
    /* Base URL to use in actions like `await page.goto("")`. */
    baseURL: process.env.CI
      ? process.env.E2E_TEST_BASE_URL
      : process.env.E2E_TEST_LOCAL_BASE_URL,
    headless: Boolean(process.env.CI),
    /* The tests check colours of the dark theme, and the app follows the OS
       setting, which Playwright otherwise emulates as light */
    colorScheme: "dark",
    /* A page that has not loaded in this time is not going to: fail with the
       navigation's own error, not by running out the test's whole timeout */
    navigationTimeout: 30_000,
    /* Collect a trace of failed tests (see https://playwright.dev/docs/trace-viewer),
       but not on CI: a trace holds everything the browser sent, the password
       and the login cookie included, and the reports of the runs on GitHub
       can be downloaded by anyone */
    trace: process.env.CI ? "off" : "retain-on-failure",
  },

  projects: [
    {
      name: "Mobile Safari",
      use: { ...devices["iPhone 12"] },
    },
    {
      name: "Chromium",
      use: { ...devices["Desktop Chrome"] },
    },
  ],
});
