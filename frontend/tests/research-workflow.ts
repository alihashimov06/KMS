import { navigateTo } from "./navigation";
import { expectControlFeedback } from "./control-feedback";
import { expect, type Page } from "@playwright/test";

export async function verifyResearchWorkflow(teacher: Page, head: Page) {
  const root = "/scientific-activities";
  await navigateTo(teacher, "Elmi fəaliyyət");
  await expect(teacher.getByText("Elmi fəaliyyət qeydi yoxdur.")).toBeVisible();
  let lastUrl = "";
  for (const category of [
    "Məqalə",
    "Konfrans",
    "Kitab",
    "Dərs vəsaiti",
    "Metodik göstəriş",
    "Qrant",
    "Metodik vəsait",
  ]) {
    const title = category + " üzrə araşdırma";
    await teacher.getByRole("link", { name: "Yeni qeyd" }).click();
    await teacher
      .getByLabel("Kateqoriya", { exact: true })
      .selectOption({ label: category });
    await teacher.getByLabel("Başlıq").fill(title);
    await teacher.getByLabel("Çıxış tarixi").fill("2026-10-15");
    await teacher.getByRole("button", { name: "Qeydi yarat" }).click();
    await expect(
      teacher.getByRole("heading", { name: title, exact: true }),
    ).toBeVisible();
    await teacher.getByRole("link", { name: "Düzəliş et" }).click();
    const stale =
      category === "Məqalə" ? await teacher.context().newPage() : undefined;
    if (stale) {
      await stale.goto(teacher.url());
      await stale.getByLabel("Başlıq").fill("Saxlanmamış düzəliş");
    }
    await teacher.getByLabel("Başlıq").fill(title + " II");
    await teacher.getByLabel("Çıxış tarixi").fill("2026-11-01");
    await teacher.getByLabel("Nəşriyyat (istəyə bağlı)").fill("KMS");
    if (category === "Kitab") {
      await teacher.getByLabel("Həmmüəllifin adı").fill("Ley");
      await teacher.getByRole("button", { name: "Leyla Həsənova", exact: true }).click();
      await teacher.getByLabel("Həmmüəllifin adı").fill("Ayla Xarici");
      await teacher.getByRole("button", { name: "“Ayla Xarici” adını əlavə et" }).click();
    }
    await teacher
      .getByLabel("Təsvir (istəyə bağlı)")
      .fill("Tədqiqat yekunlaşdı.");
    await teacher.getByRole("button", { name: "Dəyişiklikləri saxla" }).click();
    await expect(
      teacher.getByRole("heading", { name: title + " II", exact: true }),
    ).toBeVisible();
    await expect(teacher.locator("time")).toHaveAttribute(
      "datetime",
      "2026-11-01",
    );
    lastUrl = teacher.url();
    if (stale) {
      await stale.getByRole("button", { name: "Dəyişiklikləri saxla" }).click();
      await expect(stale.getByRole("alert")).toContainText("Qeyd dəyişib");
      await expect(stale.getByLabel("Başlıq")).toHaveValue(
        "Saxlanmamış düzəliş",
      );
      await stale.getByRole("link", { name: "Son versiyanı aç" }).click();
      await expect(
        stale.getByRole("heading", { name: title + " II", exact: true }),
      ).toBeVisible();
      await stale.close();
    }
    await teacher.getByRole("link", { name: "Siyahıya qayıt" }).click();
  }
  await expect(teacher.getByText("ForeignOnly")).toHaveCount(0);
  await teacher.getByLabel("Kateqoriya üzrə filtr").selectOption("Article");
  await expect(teacher.locator(".doc-record")).toHaveCount(1);
  await expect(teacher.getByText("Məqalə üzrə araşdırma II")).toBeVisible();
  await teacher.getByLabel("Kateqoriya üzrə filtr").selectOption("Book");
  await teacher.getByLabel("Müəllif", { exact: true }).selectOption({ label: "Nigar Hüseynova" });
  await teacher.getByLabel("Həmmüəllif", { exact: true }).selectOption({ label: "Leyla Həsənova" });
  await teacher.getByLabel("Çıxış tarixi").fill("2026-11-01");
  await teacher.getByLabel("Tarixdən").fill("2021-01-01");
  await teacher.getByLabel("Tarixədək").fill("2025-12-31");
  await expect(teacher.getByText("Elmi fəaliyyət qeydi yoxdur.")).toBeVisible();
  await teacher.getByLabel("Tarixədək").fill("2026-11-01");
  await expect(teacher.locator(".doc-record")).toHaveCount(1);
  await expect(teacher.locator(".doc-record")).toContainText("Kitab üzrə araşdırma II");
  await teacher.getByRole("button", { name: "Filtrləri təmizlə" }).click();
  await expect(teacher.locator(".doc-record")).toHaveCount(7);
  await navigateTo(teacher, "İş paneli");
  await expect(teacher.locator(".metrics article").first().locator("strong")).toHaveText("7");
  await expect(teacher.getByText("ForeignOnly")).toHaveCount(0);
  await navigateTo(head, "Elmi fəaliyyət");
  await expectControlFeedback(teacher.getByRole("link", { name: "Elmi fəaliyyət qeydlərim", exact: true }));
  await expectControlFeedback(teacher.locator(".dashboard-row").first());
  await expectControlFeedback(head.getByRole("button", { name: "Filtrləri təmizlə" }));
  await expect(head.locator(".doc-record")).toHaveCount(8);
  await head.getByLabel("Kateqoriya üzrə filtr").selectOption("Book");
  await head
    .getByLabel("Müəllif", { exact: true })
    .selectOption({ label: "Nigar Hüseynova" });
  await head
    .getByLabel("Həmmüəllif", { exact: true })
    .selectOption({ label: "Leyla Həsənova" });
  await head.getByLabel("Tarixdən").fill("2021-01-01");
  await head.getByLabel("Tarixədək").fill("2025-12-31");
  await expect(head.locator(".doc-record")).toHaveCount(0);
  await head.getByLabel("Tarixədək").fill("2026-12-31");
  await head.getByLabel("Çıxış tarixi").fill("2026-11-01");
  await expect(head.locator(".doc-record")).toHaveCount(1);
  await expect(head.locator(".doc-record")).toContainText("Leyla Həsənova");
  await expect(head.locator(".doc-record")).toContainText("Ayla Xarici");
  await expect(head.locator(".doc-record")).toContainText("Nigar Hüseynova");
  await head.getByRole("button", { name: "Filtrləri təmizlə" }).click();
  const peer = await head
    .getByRole("link", { name: /ForeignOnly/ })
    .getAttribute("href");
  await head
    .getByRole("link", { name: /Metodik vəsait üzrə araşdırma II/ })
    .click();
  await expect(head.getByRole("article").getByText("Nigar Hüseynova")).toBeVisible();
  await expect(head.getByRole("article").getByText("KMS", { exact: true })).toBeVisible();
  await expect(head.getByText("Tədqiqat yekunlaşdı.")).toBeVisible();
  await expect(head.getByRole("link", { name: "Düzəliş et" })).toHaveCount(0);
  await head.goto(lastUrl + "/edit");
  await expect(head.getByRole("alert")).toContainText("yalnız müəllim");
  await teacher.goto(peer! + "/edit");
  await expect(teacher.getByRole("alert")).toContainText("girişiniz yoxdur");
  await head.goto(root + "/new");
  await expect(head.getByRole("alert")).toContainText("yalnız müəllim");
  await navigateTo(teacher, "Sənədlər");
  const downloads: Record<string, string> = {};
  for (const format of ["PDF", "Excel"]) {
    const [file] = await Promise.all([
      teacher.waitForEvent("download"),
      teacher.getByRole("button", { name: format + " endir" }).click(),
    ]);
    downloads[format] = (await file.path())!;
  }
  await navigateTo(teacher, "Elmi fəaliyyət");
  await teacher.getByRole("link", { name: "Fayldan idxal et" }).click();
  const bytes = await (await import("node:fs/promises")).readFile(downloads.Excel);
  await teacher.locator('input[type="file"]').setInputFiles({ name: "qeydler.xlsx", mimeType: "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", buffer: bytes });
  await teacher.getByRole("button", { name: "Faylı oxu" }).click();
  await expect(teacher.getByRole("heading", { name: "Oxunan qeydlər (7)" })).toBeVisible();
  await teacher.getByLabel("Başlıq", { exact: true }).first().fill("İdxal sınağı");
  await teacher.getByRole("button", { name: "Seçilən işləri saxla" }).click();
  await expect(teacher.getByRole("status")).toContainText("1 iş əlavə edildi. Təkrar qeyd sayı: 6.");
  await teacher.getByRole("link", { name: "Siyahıya qayıt" }).click();
  await expect(teacher.getByText("İdxal sınağı")).toBeVisible();
  return lastUrl;
}
