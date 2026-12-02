import { navigateTo, openNavigation } from "./navigation";
import { test, expect, type Page } from "@playwright/test";

async function login(page: Page, account: string) {
  await page.getByLabel("E-poçt ünvanı").fill(account + "@example.invalid");
  await page
    .getByLabel("Şifrə", { exact: true })
    .fill(process.env.KMS_BROWSER_PASSWORD!);
  await page.getByRole("button", { name: "Daxil ol" }).click();
  await expect(page.getByRole("heading", { name: account === "head" ? "Kafedra İdarəetmə Paneli" : "İş paneli", exact: true })).toBeVisible();
}

test("HTTPS login, role dashboard, account change, read notification and restore", async ({
  page,
  context,
}) => {
  await page.goto("/");
  await page.getByRole("button", { name: "Daxil ol" }).click();
  await expect(page.getByText("Düzgün e-poçt ünvanı yazın.")).toBeVisible();
  await page.getByLabel("E-poçt ünvanı").fill("head@example.invalid");
  await page.getByLabel("Şifrə", { exact: true }).fill("WrongPassword123!");
  await page.getByRole("button", { name: "Daxil ol" }).click();
  await expect(page.getByRole("alert")).toContainText("Giriş məlumatları");
  await login(page, "head");
  await expect(
    page.locator(".department-name"),
  ).toBeVisible();
  await expect(page.locator(".overview-metric").filter({ hasText: "Gözləyən sənədlər" })).toContainText("1");
  await expect(page.getByText("Seminar protokolu")).toBeVisible();
  await expect(
    page.locator(".research-key > div").filter({ hasText: "Məqalə" }),
  ).toHaveText("Məqalə1");
  await expect(page.getByText("Oxunmamış bildirişiniz yoxdur.")).toBeVisible();
  const cookie = (await context.cookies()).find(
    (c) => c.name === "__Host-KmsRefresh",
  );
  expect(cookie?.httpOnly && cookie.secure).toBe(true);
  await page.reload();
  await expect(
    page.locator(".department-name"),
  ).toBeVisible();
  await openNavigation(page);
  await page.getByRole("button", { name: "Çıxış" }).click();
  await expect(
    page.getByRole("heading", { name: "Hesaba giriş" }),
  ).toBeVisible();
  let dashboardReads = 0;
  page.on("request", (r) => {
    if (r.url().endsWith("/dashboard")) dashboardReads++;
  });
  await login(page, "teacher");
  await openNavigation(page);
  await expect(page.getByRole("link", { name: "Hesabatlar" })).toHaveCount(0);
  await page.goto("/reports");
  await expect(page.getByRole("alert")).toContainText(
    "hesabatlarına giriş icazəniz yoxdur",
  );
  await navigateTo(page, "İş paneli");
  await page.setViewportSize({ width: 390, height: 844 });
  await expect(page.getByText("Seminar protokolu təqdim edildi")).toBeVisible();
  await openNavigation(page);
  await expect(
    page.getByRole("link", { name: "Sənədlər", exact: true }),
  ).toHaveCount(1);
  await page.goto("/documents");
  await expect(page.getByRole("button", { name: "Excel endir" })).toBeVisible();
  await page.goto("/documents/archive");
  await expect(page.getByRole("alert")).toContainText("giriş icazəniz yoxdur");

  await navigateTo(page, "İş paneli");
  expect(
    await page.evaluate(
      () => document.documentElement.scrollWidth <= innerWidth,
    ),
  ).toBe(true);
  await expect(page.getByText("head@example.invalid")).toHaveCount(0);

  await navigateTo(page, "Bildirişlər");
  await page.getByRole("button", { name: "Oxunmuş kimi işarələ" }).click();
  await expect(page.getByText("Oxunmamış bildirişiniz yoxdur.")).toBeVisible();
  await page.reload();

  await openNavigation(page);
  await expect(page.getByText("teacher@example.invalid")).toBeVisible();
  await expect(page.getByText("Oxunmamış bildirişiniz yoxdur.")).toBeVisible();
  expect(dashboardReads).toBe(0);
  await openNavigation(page);
  await page.getByRole("button", { name: "Çıxış" }).click();
  await expect(page.getByRole("heading", { name: "Hesaba giriş" })).toBeVisible();
  await page.reload();
  await expect(
    page.getByRole("heading", { name: "Hesaba giriş" }),
  ).toBeVisible();
});

test("two stale reads rotate once; component handles permission and connection errors", async ({
  page,
}) => {
  await page.goto("/");
  await expect(
    page.getByRole("heading", { name: "Hesaba giriş" }),
  ).toBeVisible();
  const expiredReads = new Set<string>();
  let refreshes = 0;
  page.on("request", (r) => {
    if (r.url().endsWith("/auth/refresh")) refreshes++;
  });
  await page.route(
    /\/api\/v1\/(departments$|notifications\?)/,
    async (route) => {
      const path = new URL(route.request().url()).pathname;
      if (!expiredReads.has(path)) {
        expiredReads.add(path);
        await expect.poll(() => expiredReads.size).toBe(2);
        await route.fulfill({ status: 401 });
      } else await route.continue();
    },
  );
  await login(page, "head");
  await expect(
    page.locator(".department-name"),
  ).toBeVisible();
  await expect(page.getByText("Oxunmamış bildirişiniz yoxdur.")).toBeVisible();
  expect(refreshes).toBe(1);
  await page.route("**/api/v1/notifications?**", (route) =>
    route.fulfill({ status: 403 }),
  );
  await page.reload();
  await expect(page.getByRole("alert")).toContainText("icazəniz yoxdur");
  await page.unroute("**/api/v1/notifications?**");
  await page.route("**/api/v1/notifications?**", (route) =>
    route.abort("connectionfailed"),
  );
  await page.getByRole("button", { name: "Yenidən cəhd et" }).click();
  await expect(page.getByRole("alert")).toContainText("əlaqə qurulmadı");
  await page.unroute("**/api/v1/notifications?**");
  await page.getByRole("button", { name: "Yenidən cəhd et" }).click();
  await expect(page.getByText("Oxunmamış bildirişiniz yoxdur.")).toBeVisible();
  await page.context().clearCookies();
  await page.reload();
  await expect(
    page.getByRole("heading", { name: "Hesaba giriş" }),
  ).toBeVisible();
});
