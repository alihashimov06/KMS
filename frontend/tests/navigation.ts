import { expect, type Page } from "@playwright/test";

export async function openNavigation(page: Page) {
  await expect
    .poll(() =>
      page.evaluate(() => document.documentElement.scrollWidth <= document.documentElement.clientWidth),
    )
    .toBe(true);
  if (
    page.viewportSize()!.width < 1024 &&
    !(await page.getByRole("dialog", { name: "Naviqasiya" }).isVisible())
  ) {
    await page.getByRole("button", { name: "Menyunu aç" }).click();
  }
  await expect(
    page.getByRole("navigation", { name: "Əsas menyu" }),
  ).toBeVisible();
}

export async function navigateTo(page: Page, name: string) {
  await openNavigation(page);
  await page
    .getByRole("navigation")
    .getByRole("link", { name, exact: true })
    .click();
  await expect(page.getByRole("dialog", { name: "Naviqasiya" })).toBeHidden();
}

