import { navigateTo } from "./navigation";
import { expectControlFeedback } from "./control-feedback";
import { expect, type Page } from "@playwright/test";

async function expectActionRow(page: Page, count: number) {
  const row = page.getByRole("group", { name: "Plan əməliyyatları" });
  const buttons = row.getByRole("button");
  await expect(buttons).toHaveCount(count);
  const boxes = await buttons.evaluateAll(items => items.map(item => {
    const { top, left, right } = item.getBoundingClientRect();
    return { top, left, right };
  }));
  const rightEdge = await row.evaluate(el => Math.min(el.getBoundingClientRect().right, document.documentElement.clientWidth));
  expect(boxes[0].left).toBeGreaterThanOrEqual(0);
  for (const [index, box] of boxes.entries()) {
    expect(box.top).toBeCloseTo(boxes[0].top, 0);
    expect(box.right).toBeLessThanOrEqual(rightEdge + 0.5);
    if (index > 0) expect(box.left).toBeGreaterThan(boxes[index - 1].right);
  }
}

export async function verifyWorkPlan(teacher: Page, head: Page) {
  await navigateTo(head, "Fərdi iş planları");
  await head.getByLabel("Müəllim", {exact: true}).selectOption({label: "Nigar Hüseynova"});
  await head.getByLabel("Tədris ili").selectOption({label: "Cari tədris ili"});
  await head.getByRole("button", {name: "Plan yarat"}).click();
  await expectActionRow(head, 3);
  await expectControlFeedback(head.getByRole("button", {name: "Fəaliyyət əlavə et"}));
  await head.getByRole("button", {name: "Fəaliyyət əlavə et"}).click();
  await head.getByLabel("Təsvir").fill("Açıq mühazirə");
  await head.getByLabel("Planlaşdırılan nəticə").fill("Mühazirə materialı");
  await head.getByRole("button", {name: "Dəyişiklikləri saxla"}).click();
  await expect(head.getByRole("button", {name: "Dəyişiklikləri saxla"})).toBeDisabled();
  await teacher.goto(head.url());
  await expect(teacher.getByLabel("Təsvir")).toHaveValue("Açıq mühazirə");
  await expectActionRow(teacher, 4);
  await expectControlFeedback(teacher.getByRole("button", {name: "Planı sil", exact: true}));
  await teacher.getByRole("button", {name: "Planı sil", exact: true}).click();
  await teacher.getByRole("button", {name: "Ləğv et", exact: true}).click();
  await expect(teacher.getByRole("button", {name: "Planı sil", exact: true})).toBeFocused();
  await teacher.getByRole("button", {name: "Planı sil", exact: true}).click();
  await expectControlFeedback(teacher.getByRole("button", {name: "Bəli, planı sil"}));
  await teacher.getByRole("button", {name: "Bəli, planı sil"}).click();
  await expect(teacher.getByText("Plan yoxdur.")).toBeVisible();
  await navigateTo(teacher, "Fərdi iş planları");
  await teacher
    .getByLabel("Tədris ili")
    .selectOption({ label: "Cari tədris ili" });
  await teacher.getByRole("button", { name: "Plan yarat" }).click();
  const status = teacher.locator(".doc-status"),
    decision = head.locator(".doc-status");
  await expect(status).toHaveText("Qaralama");
  const url = teacher.url();
  const submit = teacher.getByRole("button", { name: "Müdirə göndər" });
  await expect(submit).toBeDisabled();
  await head.goto(url);
  await expect(decision).toHaveText("Qaralama");
  await teacher.getByRole("button", { name: "Fəaliyyət əlavə et" }).click();
  await teacher.getByLabel("Təsvir").fill("Seminar hazırlamaq");
  await teacher.getByLabel("Planlaşdırılan nəticə").fill("Seminar materialı");
  await teacher.getByRole("button", { name: "Dəyişiklikləri saxla" }).click();
  await submit.click();
  await expect(status).toHaveText("Təsdiq gözləyir");
  await expect(teacher.getByRole("button", { name: "Təsdiqlə" })).toHaveCount(
    0,
  );
  await expect(teacher.getByLabel("Təsvir")).toHaveCount(0);
  await head.goto("/work-plans");
  await head.getByRole("link", { name: /Cari tədris ili.*Nigar/ }).click();
  await expect(
    head.getByRole("button", { name: "Düzəlişə qaytar" }),
  ).toBeDisabled();
  await head.getByLabel("Qaytarma səbəbi").fill("Seminar sayını göstərin.");
  await head.getByRole("button", { name: "Düzəlişə qaytar" }).click();
  await expect(decision).toHaveText("Düzəlişə qaytarılıb");
  await teacher.reload();
  await expect(teacher.getByText("Seminar sayını göstərin.")).toBeVisible();
  await teacher
    .getByLabel("Planlaşdırılan nəticə")
    .fill("İki seminar materialı");
  await teacher.getByRole("button", { name: "Dəyişiklikləri saxla" }).click();
  await submit.click();
  await expect(status).toHaveText("Təsdiq gözləyir");
  await head.reload();
  await expect(head.getByText(/İki seminar materialı/)).toBeVisible();
  await head.getByRole("button", { name: "Təsdiqlə" }).click();
  await expect(decision).toHaveText("Təsdiqlənib");
  await teacher.reload();
  await expect(status).toHaveText("Təsdiqlənib");
  await expect(submit).toHaveCount(0);
  await head.getByRole("button", {name: "Qaralamaya qaytar"}).click();
  await expect(decision).toHaveText("Qaralama");
  await head.getByRole("button", {name: "Planı sil", exact: true}).click();
  await head.getByRole("button", {name: "Bəli, planı sil"}).click();
  await expect(head.getByText("Plan yoxdur.")).toBeVisible();
  return url;
}

