import { defineNetworkFixture, type NetworkFixture } from "@msw/playwright";
import { type BrowserContext, test as testBase } from "@playwright/test";
import { type AnyHandler, http, HttpResponse } from "msw";

import { handlers, SESSION_COOKIE } from "./mocks/handlers.ts";

interface Fixtures {
  handlers: AnyHandler[];
  network: NetworkFixture;
}

// The mock backend's "who is logged in", answered from the browser's own
// cookies instead of the request's Cookie header, which is what the handler
// in handlers.ts goes by. Here the requests are caught by Playwright, and
// WebKit ("Mobile Safari") hands those over without their cookies, so that
// handler would find nobody logged in after a reload of the page. (It is not
// needed when the app does its own mocking, as under the dev server, but
// does no harm there: the cookie is the same one.)
function sessionFromBrowserCookies(context: BrowserContext): AnyHandler {
  return http.get("/api/session", async ({ request }) => {
    const cookies = await context.cookies(request.url);
    const email = cookies.find(
      (cookie) => cookie.name === SESSION_COOKIE,
    )?.value;
    return email
      ? HttpResponse.json({ email: decodeURIComponent(email) }, { status: 200 })
      : new HttpResponse(null, { status: 401 });
  });
}

export const test =
  process.env.VITE_USE_MOCK_HTTP_CALLS === "true"
    ? testBase.extend<Fixtures>({
        // Initial list of the network handlers.
        handlers: [handlers, { option: true }],

        // A fixture you use to control the network in your tests.
        // Access the network fixture in your tests and use it as the `setupWorker()` API.
        // No more disrupted context between processes.
        // NOTE: This would be slightly tricky to implement in this app's tests due to the conditional export here, so it's not used currently
        network: [
          async ({ context, handlers: initialHandlers }, use) => {
            const network = defineNetworkFixture({
              context,
              // The first handler that matches a request answers it
              handlers: [
                sessionFromBrowserCookies(context),
                ...initialHandlers,
              ],
              // Also route image requests through the handlers, so mock image
              // URLs are served (see the placeholder image in handlers.ts)
              // instead of 404ing on the real image CDNs.
              skipAssetRequests: false,
            });

            await network.enable();
            await use(network);
            await network.disable();
          },
          { auto: true },
        ],
      })
    : testBase;
