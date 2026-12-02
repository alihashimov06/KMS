import { expect, type Page } from "@playwright/test";
export async function signIn(page: Page, account: string) {
  await page.goto("/");
  await page.getByLabel("E-poçt ünvanı").fill(account + "@example.invalid");
  await page
    .getByLabel("Şifrə", { exact: true })
    .fill(process.env.KMS_BROWSER_PASSWORD!);
  await page.getByRole("button", { name: "Daxil ol" }).click();
  await expect(page.getByRole("heading", { name: /^(İş paneli|Kafedra İdarəetmə Paneli)$/ })).toBeVisible();
}
