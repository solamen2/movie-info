import { rm } from "node:fs/promises";
import path from "node:path";

import react from "@vitejs/plugin-react";
import { defineConfig, type Plugin } from "vite";

// Keeps MSW's service worker out of the build. It lives in public/, where
// the dev server serves it from for mock mode (see enableMocking in
// src/main.tsx), and Vite copies everything in public/ into a build; but a
// build never mocks, so there the file would only be 20 kB that nothing asks
// for.
function withoutMockServiceWorker(): Plugin {
  let outDir = "";
  return {
    name: "without-mock-service-worker",
    apply: "build",
    configResolved(config) {
      outDir = path.resolve(config.root, config.build.outDir);
    },
    async closeBundle() {
      await rm(path.join(outDir, "mockServiceWorker.js"), { force: true });
    },
  };
}

// https://vite.dev/config/
export default defineConfig({
  plugins: [react(), withoutMockServiceWorker()],
  server: {
    port: 8081,
    strictPort: true,
    proxy: {
      "/api": {
        target: "http://localhost:8080",
        changeOrigin: true,
        secure: false,
        configure: (proxy) => {
          proxy.on("error", (err) => {
            console.log("proxy error", err);
          });
          // One line per call to the backend, once it has answered
          proxy.on("proxyRes", (proxyRes, req) => {
            console.log("API:", req.method, req.url, proxyRes.statusCode);
          });
        },
      },
    },
  },
});
