import {verifyStaff} from "./staff-workflow";
import { navigateTo, openNavigation } from "./navigation";
import { expect, test } from "@playwright/test";
import { verifyMeetings } from "./meeting-workflow";
import { verifyWorkPlan } from "./work-plan-workflow";
import { signIn } from "./sign-in";
import { readFile } from "node:fs/promises";

import { verifyResearchWorkflow } from "./research-workflow";

test("documents, staff and scientific activities respect role and department access", async ({
  page: secretary,
  browser,
  baseURL,
  viewport,
  isMobile,
  hasTouch,
}) => {
  test.setTimeout(120000);
  const managerContext = await browser.newContext({
    baseURL,
    viewport,
    isMobile,
    hasTouch,
    ignoreHTTPSErrors: true,
  });
  const head = await managerContext.newPage();
  const title = "Tədris planının icmalı";
  const original = Buffer.from("%PDF-1.4\nOriginal\n%%EOF");
  const revised = Buffer.from("%PDF-1.4\nRevised\n%%EOF");
  await signIn(secretary, "secretary");
  await expect(secretary.getByRole("heading", { name: "Katibin iş paneli" })).toBeVisible();
  await expect(secretary.locator(".metrics article strong")).toHaveCount(3);
  await openNavigation(secretary);
  await expect(
    secretary.getByRole("link", { name: "Elmi fəaliyyət", exact: true }),
  ).toHaveCount(0);
  await secretary.goto("/scientific-activities");
  await expect(secretary.getByRole("alert")).toContainText(
    "giriş icazəniz yoxdur",
  );
  await openNavigation(secretary);
  await expect(secretary.getByRole("link", { name: "Hesabatlar" })).toHaveCount(
    0,
  );
  await secretary.goto("/reports");
  await expect(secretary.getByRole("alert")).toContainText(
    "hesabatlarına giriş icazəniz yoxdur",
  );
  await navigateTo(secretary, "Sənədlər");
  await secretary.getByRole("link", { name: "Yeni sənəd" }).click();
  await secretary.getByLabel("Sənədin başlığı").fill(title);
  await secretary.getByLabel("Kateqoriya").fill("İcmal");
  const file = secretary.getByLabel("PDF faylı");
  await file.setInputFiles({
    name: "invalid.pdf",
    mimeType: "application/pdf",
    buffer: Buffer.from("plain text"),
  });
  await secretary.getByRole("button", { name: "Qaralama kimi yüklə" }).click();
  await expect(secretary.getByRole("alert")).toContainText("PDF");
  await file.setInputFiles({
    name: "original.pdf",
    mimeType: "application/pdf",
    buffer: original,
  });
  await secretary.getByRole("button", { name: "Qaralama kimi yüklə" }).click();
  await expect(secretary.getByRole("heading", { name: title })).toBeVisible();
  const url = secretary.url();
  await secretary.getByRole("button", { name: "Yoxlamaya göndər" }).click();
  await expect(secretary.locator(".doc-status")).toHaveText("Yoxlamada");
  await expect(secretary.getByRole("button", { name: "Təsdiqlə" })).toHaveCount(
    0,
  );
  await signIn(head, "reviewer");
  await head.getByRole("link", { name: title }).click();
  const staleReview = await head.context().newPage();
  await staleReview.goto(url);
  await expect(
    staleReview.getByRole("button", { name: "Təsdiqlə" }),
  ).toBeVisible();
  await head.getByRole("button", { name: "Düzəlişə qaytar" }).click();
  await expect(
    head.getByRole("button", { name: "Səbəblə qaytar" }),
  ).toBeDisabled();
  await head.getByLabel("Qaytarma səbəbi").fill("Tarixi dəqiqləşdirin.");
  await head.getByRole("button", { name: "Səbəblə qaytar" }).click();
  await expect(head.locator(".doc-status")).toHaveText("Düzəlişə qaytarılıb");
  await staleReview.getByRole("button", { name: "Təsdiqlə" }).click();
  await expect(staleReview.getByRole("alert")).toContainText("Sənəd dəyişib");
  await expect(staleReview.locator(".doc-status")).toHaveText(
    "Düzəlişə qaytarılıb",
  );
  await staleReview.close();
  await secretary.reload();
  await expect(secretary.getByText("Tarixi dəqiqləşdirin.")).toBeVisible();
  await expect(
    secretary.getByRole("button", { name: "Yoxlamaya göndər" }),
  ).toHaveCount(0);
  await secretary.getByLabel("PDF faylı").setInputFiles({
    name: "updated.pdf",
    mimeType: "application/pdf",
    buffer: revised,
  });
  await secretary.getByRole("button", { name: "Versiyanı yüklə" }).click();
  await secretary.getByRole("button", { name: "Yoxlamaya göndər" }).click();
  await expect(secretary.locator(".doc-status")).toHaveText("Yoxlamada");
  await head.reload();
  await head.getByRole("button", { name: "Təsdiqlə" }).click();
  await expect(head.locator(".doc-status")).toHaveText("Təsdiqlənib");
  await head.getByRole("button", { name: "Arxivləşdir" }).click();
  await expect(head.locator(".doc-status")).toHaveText("Arxivdə");
  await head.getByRole("link", { name: "Arxivə qayıt" }).click();
  await head.getByRole("link", { name: new RegExp(title) }).click();
  for (const [number, bytes] of [
    [1, original],
    [2, revised],
  ] as const) {
    const download = head.waitForEvent("download");
    await head.getByRole("button", { name: `Versiya ${number} endir` }).click();
    expect(await readFile((await (await download).path())!)).toEqual(bytes);
  }
  await navigateTo(head, "Sənədlər");
  await expect(head.getByText("Bu siyahıda sənəd yoxdur.")).toBeVisible();
  const teacherContext = await browser.newContext({
    baseURL,
    viewport,
    isMobile,
    hasTouch,
    ignoreHTTPSErrors: true,
  });
  const teacher = await teacherContext.newPage();
  await signIn(teacher, "executor");
  await navigateTo(head, "Bildirişlər");
  const search = head.getByRole("combobox", { name: "Əməkdaş axtar" });
  const choices = head.getByRole("listbox", { name: "Uyğun əməkdaşlar" });
  await search.focus();
  await expect(choices).toBeHidden();
  await search.fill("igar");
  await expect(choices).toContainText("Uyğun əməkdaş tapılmadı");
  await search.fill("n");
  await expect(choices.getByRole("option")).toHaveCount(1);
  await expect(choices).toContainText("Nigar Hüseynova");
  await search.press("Escape");
  await expect(choices).toBeHidden();
  await search.fill("ni");
  await head.getByLabel("Bildirişin mətni").click();
  await expect(choices).toBeHidden();
  await search.fill("executor@");
  await search.press("ArrowDown");
  await search.press("Enter");
  await expect(choices).toBeHidden();
  await expect(search).toHaveValue("");
  await head.getByLabel("Bildirişin mətni").fill("Fərdi bildiriş sınağı");
  await head.getByRole("button", { name: "Göndər", exact: true }).click();
  await expect(head.getByRole("status")).toContainText("1 əməkdaşa göndərildi");
  await navigateTo(teacher, "Bildirişlər");
  await expect(teacher.getByText("Fərdi bildiriş sınağı")).toBeVisible();
  await verifyStaff(head,teacher);
  const researchUrl =
    await test.step("teacher edits all seven research categories; head has department-only read access", () =>
      verifyResearchWorkflow(teacher, head));
  const planUrl =
    await test.step("teacher revises and resubmits the annual plan for approval", () =>
      verifyWorkPlan(teacher, head));
  await secretary.goto(planUrl);
  await expect(secretary.getByRole("alert")).toContainText(
    "giriş icazəniz yoxdur",
  );
  const meetingUrl =
    await test.step("department meeting access and concurrent editing", () =>
      verifyMeetings(secretary, head, teacher));
  await teacherContext.close();
  await managerContext.close();
  await openNavigation(secretary);
  await secretary.getByRole("button", { name: "Çıxış" }).click();
  await expect(
    secretary.getByRole("heading", { name: "Hesaba giriş" }),
  ).toBeVisible();
  await signIn(secretary, "head");
  await secretary.goto("/meetings");
  await expect(secretary.getByText("İclas yoxdur.")).toBeVisible();
  await secretary.goto(meetingUrl);
  await expect(secretary.getByRole("alert")).toContainText("İclas tapılmadı");
  await secretary.goto(url);
  await expect(secretary.getByRole("alert")).toContainText("Sənəd tapılmadı");
  await secretary.goto(planUrl);
  await expect(secretary.getByRole("alert")).toContainText("Plan tapılmadı");
  await secretary.goto(researchUrl);
  await expect(secretary.getByRole("alert")).toContainText("girişiniz yoxdur");
});
