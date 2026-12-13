import { defineNetworkFixture, type NetworkFixture } from "@msw/playwright";
import { test as testBase } from "@playwright/test";
import { type AnyHandler } from "msw";

import { handlers } from "./mocks/handlers.ts";

interface Fixtures {
  handlers: AnyHandler[];
  network: NetworkFixture;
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
              handlers: initialHandlers,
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
