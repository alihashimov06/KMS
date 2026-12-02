import { navigateTo, openNavigation } from "./navigation";
import { expect, test, type Page } from "@playwright/test";
import { execFileSync } from "node:child_process";

async function login(page: Page, alias: string) {
  await page.getByLabel("E-poçt ünvanı").fill(alias + "@example.invalid");
  await page
    .getByLabel("Şifrə", { exact: true })
    .fill(process.env.KMS_BROWSER_PASSWORD!);
  await page.getByRole("button", { name: "Daxil ol" }).click();
  await navigateTo(page, "Hesabatlar");
}

test("department head downloads the research report in both formats and cannot export another department", async ({
  page,
}, info) => {
  await page.goto("/reports");
  await expect(page).toHaveURL(/\/login$/);
  await login(page, "head");
  await expect(
    page.getByRole("heading", { name: "İnformatika kafedrası" }),
  ).toBeVisible();
  let firstDepartmentReport = "";
  for (const [kind, title] of [
    ["scientific-activities", "Elmi fəaliyyət"],
  ]) {
    const card = page.getByRole("article", { name: title, exact: true });
    for (const [format, label] of [
      ["pdf", "PDF"],
      ["xlsx", "Excel"],
    ]) {
      const [download, response] = await Promise.all([
        page.waitForEvent("download"),
        page.waitForResponse((r) =>
          r.url().endsWith("/reports/" + kind + "?format=" + format),
        ),
        card.getByRole("button", { name: label + " endir" }).click(),
      ]);
      expect(response.status()).toBe(200);
      expect(response.headers()["content-type"]).toBe(
        format === "pdf"
          ? "application/pdf"
          : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
      );
      expect(download.suggestedFilename()).toMatch(
        new RegExp("^" + kind + "-[0-9a-f-]{36}\\." + format + "$"),
      );
      await download.saveAs(info.outputPath(kind + "." + format));
      if (format === "pdf")
        firstDepartmentReport = response.url();
    }
  }
  execFileSync("dotnet", [
    "run",
    "--no-build",
    "--project",
    "../backend/tests/KMS.BrowserFixture",
    "--",
    "verify-reports",
    info.outputDir,
  ]);
  await openNavigation(page);
  await page.getByRole("button", { name: "Çıxış" }).click();
  await login(page, "reviewer");
  await expect(
    page.getByRole("heading", { name: "Sənəd sınaq kafedrası" }),
  ).toBeVisible();
  // Keep the second head's real session and request the first department's export.
  await page.route("**/reports/scientific-activities?format=pdf", (route) =>
    route.continue({ url: firstDepartmentReport }),
  );
  const denied = page.waitForResponse(
    (r) => r.status() === 404 && r.url().includes("/reports/scientific-activities"),
  );
  await page
    .getByRole("article", { name: "Elmi fəaliyyət" })
    .getByRole("button", { name: "PDF endir" })
    .click();
  await denied;
  await expect(page.getByRole("alert")).toContainText(
    "hesabata girişiniz yoxdur",
  );
});

