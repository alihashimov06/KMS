import { expect, test } from "@playwright/test";

test("head overview uses the current year's plans across pages and opens role navigation", async ({ page }) => {
  await page.route("**/api/v1/**", async route => {
    const url = new URL(route.request().url());
    const path = url.pathname.replace("/api/v1/", "");
    if (path === "auth/refresh") return route.fulfill({ json: { accessToken: "test" } });
    if (path === "auth/me") return route.fulfill({ json: { userName: "head@example.invalid", roles: ["DepartmentHead"] } });
    if (path === "staff") return route.fulfill({ json: [{ id: "a" }, { id: "b" }] });
    if (path === "notifications/recipients") return route.fulfill({ json: [] });
    if (path === "departments/d/dashboard") return route.fulfill({ json: {
      asOfDate: "2026-11-27", pendingDocuments: [], pendingDocumentCount: 0,
      scientificActivities: { total: 5, article: 3, book: 2 },
    } });
    let items: object[] = [];
    let total = 0;
    if (path === "departments") items = [{ id: "d", name: "Sınaq kafedrası" }];
    if (path === "academic-years") items = [
      { id: "next", name: "2027–2028", startsOn: "2027-09-01", endsOn: "2028-08-31" },
      { id: "current", name: "2026–2027", startsOn: "2026-09-01", endsOn: "2027-08-31" },
    ];
    if (path === "work-plans") {
      expect(url.searchParams.get("academicYearId")).toBe("current");
      total = 101;
      items = url.searchParams.get("page") === "1" ? Array.from({ length: 100 }, (_, id) => ({ id, status: "Approved" })) :
        [{ id: 101, status: "Submitted" }];
    }
    return route.fulfill({ json: { items, total: total || items.length, page: 1, pageSize: 100 } });
  });
  await page.goto("/");
  await expect(page.locator(".year-badge")).toHaveText("2026–2027 tədris ili");
  await expect(page.locator(".overview-metric strong")).toHaveText(["2", "5", "101", "0"]);
  await expect(page.locator(".plan-bar strong")).toHaveText(["0", "1", "0", "100"]);
  await expect(page.locator(".research-key dd")).toHaveText(["3", "2"]);
  await page.getByRole("button", { name: "Görünüş parametrləri" }).click();
  await page.getByLabel("Yığcam görünüş").check();
  await page.keyboard.press("Escape");
  await expect(page.locator(".workspace-bar")).toHaveAttribute("data-compact", "true");
  await page.getByRole("button", { name: "Bölmə axtar" }).click();
  await page.getByRole("searchbox").fill("bildir");
  await page.getByRole("dialog").getByRole("link", { name: "Bildirişlər" }).click();
  await expect(page).toHaveURL(/\/notifications$/);
  await expect(page.getByRole("heading", { name: "Bildirişlər", exact: true })).toBeVisible();
  await expect(page.getByRole("button", { name: "Göndər", exact: true })).toBeDisabled();
  await expect(page.getByRole("dialog")).toHaveCount(0);
});

test("empty department and retryable notification write in the workspace", async ({ page }) => {
  let marked = false;
  let attempts = 0;
  await page.route("**/api/v1/**", async (route) => {
    const path = new URL(route.request().url()).pathname;
    if (path.endsWith("/refresh")) {
      return route.fulfill({ json: { accessToken: "component-test" } });
    }
    if (path.endsWith("/me")) {
      return route.fulfill({ json: { id: "head", userName: "head@example.invalid", roles: ["DepartmentHead"] } });
    }
    if (path.endsWith("/departments")) {
      return route.fulfill({ json: { items: [], total: 0, page: 1, pageSize: 25 } });
    }
    if (path.endsWith("/notifications")) {
      const items = marked ? [] : [{ id: "notice", message: "Sənəd təqdim edildi", createdAt: "2026-11-23T10:00:00Z" }];
      return route.fulfill({ json: { items, total: items.length, page: 1, pageSize: 10 } });
    }
    if (path.endsWith("/notice/read") && route.request().method() === "PUT") {
      if (++attempts === 1) return route.abort("connectionfailed");
      marked = true;
      return route.fulfill({ status: 204 });
    }
    throw new Error("Unexpected component request: " + path);
  });
  await page.goto("/");
  await expect(page.getByText("Kafedra tapılmadı.")).toBeVisible();
  const mark = page.getByRole("button", { name: "Oxunmuş kimi işarələ" });
  await mark.click();
  await expect(page.getByRole("alert")).toContainText("əlaqə qurulmadı");
  await expect(page.getByText("Sənəd təqdim edildi")).toBeVisible();
  await mark.click();
  await expect(page.getByText("Oxunmamış bildirişiniz yoxdur.")).toBeVisible();
});

test("first login requests a code and accepts the replacement password", async ({ page }) => {
  let mailAvailable = false;
  await page.route("**/auth/refresh", r => r.fulfill({ status: 401 }));
  await page.route("**/auth/forgot-password", r => {
    expect(r.request().postDataJSON()).toEqual({ email: "new@example.invalid" });
    return r.fulfill({ status: mailAvailable ? 202 : 503 });
  });
  await page.route("**/auth/reset-password", r => {
    expect(r.request().postDataJSON()).toEqual({ email: "new@example.invalid", token: "test-code", newPassword: "Test-password123!" });
    return r.fulfill({ status: 204 });
  });
  await page.goto("/");
  await page.getByRole("button", { name: "İlk giriş və ya şifrə bərpası" }).click();
  await page.getByLabel("E-poçt ünvanı").fill("new@example.invalid");
  await page.getByRole("button", { name: "Kod istə" }).click();
  await expect(page.getByRole("alert")).toContainText("e-poçt kodu göndərmək mümkün deyil");
  await expect(page.getByLabel("E-poçtdakı kod")).toHaveCount(0);
  mailAvailable = true;
  await page.getByRole("button", { name: "Kod istə" }).click();
  await page.getByLabel("E-poçtdakı kod").fill("test-code");
  await page.getByLabel("Yeni şifrə").fill("Test-password123!");
  await page.getByRole("button", { name: "Şifrəni saxla" }).click();
  await expect(page.getByRole("status")).toContainText("Şifrə saxlanıldı");
});
