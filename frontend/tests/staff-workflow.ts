import { expect, type Page } from "@playwright/test";
import { navigateTo } from "./navigation";
import { expectControlFeedback } from "./control-feedback";
export async function verifyStaff(head: Page, teacher: Page) {
  await navigateTo(head, "Əməkdaşlar");
  await expect(head.getByText("Nigar Hüseynova", { exact: true })).toHaveCount(
    1,
  );
  await expect(head.getByText("Aysel Əliyeva", { exact: true })).toHaveCount(0);
  await head
    .getByLabel("Rol", { exact: true })
    .selectOption("DepartmentSecretary");
  await head.getByRole("button", { name: "Məlumatları yenilə" }).click();
  await head.getByLabel("Ad və soyad").fill("Pilot katibi");
  await head.getByLabel("Doğum tarixi").fill("1990-06-10");
  await head.getByLabel("İşə başlama tarixi").fill("2018-09-01");
  await head.getByRole("button", { name: "Saxla" }).click();
  await head.getByLabel("Ad, e-poçt və ya vəzifə").fill("Pilot");
  await head.getByLabel("Minimum yaş").fill("30");
  await head.getByLabel("Minimum iş stajı (il)").fill("5");
  await expect(head.locator(".doc-record")).toHaveCount(1);
  await head.getByLabel("Maksimum yaş").fill("25");
  await expect(head.locator(".doc-record")).toHaveCount(0);
  const clearFilters = head.getByRole("button", { name: "Filtrləri təmizlə" });
  await expectControlFeedback(clearFilters);
  await clearFilters.click();
  await expect(head.getByLabel("Rol", { exact: true })).toHaveValue("");
  await expect(head.getByLabel("Maksimum yaş")).toHaveValue("");
  await expect(head.getByText("Nigar Hüseynova", { exact: true })).toBeVisible();
  for (const role of ["Teacher", "DepartmentSecretary"]) {
    await head.getByRole("button", { name: "Əlavə et" }).click();
    await head.getByLabel("Ad", { exact: true }).fill("Yeni");
    await head.getByLabel("Soyad").fill(role);
    await head.getByLabel("E-poçt").fill(role + "@staff.example.invalid");
    await head.getByLabel("Rol").selectOption(role);
    await head.getByRole("button", { name: "Əlavə et" }).click();
    await expect(head.getByText("Yeni " + role, { exact: true })).toBeVisible();
  }
  await teacher.goto("/staff");
  await expect(teacher.getByRole("alert")).toContainText("icazəniz yoxdur");
}
