import { defineConfig } from "@playwright/test";
import { randomBytes, randomUUID } from "node:crypto";

process.env.KMS_BROWSER_RUN ??= randomUUID().replaceAll("-", "");
process.env.KMS_BROWSER_PASSWORD ??= randomBytes(24).toString("hex") + "aA1!";
const phone = process.env.KMS_BROWSER_LAYOUT === "phone";
export default defineConfig({
  testDir: "./tests",
  workers: 1,
  globalTeardown: "./tests/cleanup.ts",
  use: {
    baseURL: "https://localhost:5179",
    ignoreHTTPSErrors: true,
    channel: "msedge",
    viewport: phone
      ? { width: 390, height: 844 }
      : { width: 1360, height: 920 },
    isMobile: phone,
    hasTouch: phone,
  },
  webServer: [
    {
      command: "pwsh -NoProfile -File tests/start-api.ps1",
      url: "https://localhost:7259/health/ready",
      ignoreHTTPSErrors: true,
      timeout: 120000,
    },
    {
      command: "npm run dev -- --port 5179",
      url: "https://localhost:5179",
      ignoreHTTPSErrors: true,
      env: { KMS_API_ORIGIN: "https://localhost:7259" },
    },
  ],
});
