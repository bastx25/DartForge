import { defineConfig } from "vite";
import plugin from "@vitejs/plugin-react";
import tailwindcss from "@tailwindcss/vite";

// https://vitejs.dev/config/
export default defineConfig({
  plugins: [plugin(), tailwindcss()],
  server: {
    port: 49622,
    proxy: {
      "/api": {
        target: process.env.VITE_API_PROXY_TARGET || "http://localhost:5108",
        changeOrigin: true,
        secure: false,
      },
    },
    allowedHosts: ["dartdashboard.landjugend-lasberg.at"],
  },
});
