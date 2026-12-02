import { navigateTo } from "./navigation";
import { expect, type Page } from "@playwright/test";

async function create(page: Page, title: string) {
  await navigateTo(page, "Kafedra iclasları");
  await page.getByRole("link", { name: "Yeni iclas" }).click();
  await page.getByLabel("İclasın adı").fill(title);
  await page.getByLabel("Başlama vaxtı").fill("2027-01-20T10:30");
  await page.getByRole("button", { name: "İclas yarat" }).click();
  await expect(page.getByRole("heading", { name: title })).toBeVisible();
  return page.url();
}
export async function verifyMeetings(
  secretary: Page,
  head: Page,
  teacher: Page,
) {
  await create(head, "Müdirin işçi iclası");
  const url = await create(secretary, "Semestr üzrə kafedra iclası");
  await teacher.goto(url);
  await expect(teacher.getByRole("alert")).toContainText("İclas tapılmadı");
  await head.goto(url);
  await head.getByRole("button", { name: "Protokol üzrə düzəliş" }).click();
  await head.getByLabel("Protokolun mətni").fill("İclas açıldı.");
  await secretary
    .getByRole("button", { name: "Gündəlik üzrə düzəliş" })
    .click();
  await secretary
    .getByLabel(/Gündəlik mövzuları/)
    .fill("Semestr planı\nTəcrübə cədvəli");
  await secretary.getByRole("button", { name: "Saxla" }).click();
  await expect(secretary.getByRole("listitem")).toHaveText([
    "Semestr planı",
    "Təcrübə cədvəli",
  ]);
  await head.getByRole("button", { name: "Saxla" }).click();
  await expect(head.getByRole("alert")).toContainText("İclas başqa istifadəçi");
  await head.getByRole("button", { name: "Cari versiyanı aç" }).click();
  await head.getByRole("button", { name: "İştirakçılar üzrə düzəliş" }).click();
  await expect(
    head.getByLabel("teacher@example.invalid", { exact: true }),
  ).toHaveCount(0);
  await head
    .getByLabel("executor@example.invalid", { exact: true })
    .selectOption("Present");
  await head.getByRole("button", { name: "Saxla" }).click();
  await expect(
    head
      .locator(".data-row")
      .filter({ hasText: "executor@example.invalid" })
      .getByText("İştirak edib", { exact: true }),
  ).toBeVisible();
  await head.getByRole("button", { name: "Protokol üzrə düzəliş" }).click();
  await head.getByLabel("Protokolun mətni").fill("Cədvəl müzakirə edildi.");
  await head.getByRole("button", { name: "Saxla" }).click();
  await expect(
    head.locator("p").filter({ hasText: "Cədvəl müzakirə edildi." }),
  ).toBeVisible();
  await secretary.reload();
  await secretary.getByRole("button", { name: "Qərar əlavə et" }).click();
  await secretary.getByLabel("Qərarın mətni").fill("Cədvəl təqdim edilsin.");
  await secretary.getByRole("button", { name: "Saxla" }).click();
  await expect(
    secretary
      .locator(".data-row")
      .filter({ hasText: "Cədvəl təqdim edilsin." }),
  ).toBeVisible();
  await head.reload();
  await head.getByRole("button", { name: "Qərarı dəyiş" }).click();
  await head.getByLabel("Qərarın mətni").fill("Cədvəl təsdiqlənsin.");
  await head.getByRole("button", { name: "Saxla" }).click();
  await expect(
    head.locator(".data-row").filter({ hasText: "Cədvəl təsdiqlənsin." }),
  ).toBeVisible();
  await teacher.goto("/meetings");
  await teacher
    .getByRole("link", { name: /Semestr üzrə kafedra iclası/ })
    .click();
  await expect(teacher.getByText("Cədvəl təsdiqlənsin.")).toBeVisible();
  await expect(
    teacher.getByRole("button", { name: "Qərar əlavə et" }),
  ).toHaveCount(0);
  await teacher.goto("/meetings/new");
  await expect(teacher.getByRole("alert")).toContainText("icazəniz yoxdur");
  return url;
}

