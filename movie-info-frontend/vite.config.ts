import react from "@vitejs/plugin-react";
import { defineConfig } from "vite";

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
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
