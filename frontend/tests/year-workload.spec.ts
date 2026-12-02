import { expect, test, type Locator } from "@playwright/test";
import { setTimeout as wait } from "node:timers/promises";
import { openNavigation } from "./navigation";

async function expectSearchIconSpacing(input: Locator) {
  await expect(input).toBeVisible();
  const gap = await input.evaluate((field) => {
    const icon = field.parentElement!.querySelector("svg")!;
    const style = getComputedStyle(field);
    const textStart = field.getBoundingClientRect().left
      + parseFloat(style.borderLeftWidth) + parseFloat(style.paddingLeft);
    return textStart - icon.getBoundingClientRect().right;
  });
  expect(gap).toBeGreaterThanOrEqual(8);
}

test("workload revisions keep the shared lecture once, isolate departments and gate downstream stages", async ({
  page,
  request,
}) => {
  test.setTimeout(240000);
  // The full suite shares the same one-minute login window on localhost.
  async function loginResponse<T extends { status(): number }>(
    submit: () => Promise<T>,
  ) {
    const response = await submit();
    if (response.status() !== 429) return response;
    await wait(60_000);
    return submit();
  }
  await page.goto("/");
  await page.getByLabel("E-poçt ünvanı").fill("head@example.invalid");
  await page
    .getByLabel("Şifrə", { exact: true })
    .fill(process.env.KMS_BROWSER_PASSWORD!);
  const headLogin = await loginResponse(async () => {
    const response = page.waitForResponse(
      (r) =>
        r.url().endsWith("/api/v1/auth/login") &&
        r.request().method() === "POST",
    );
    await page.getByRole("button", { name: "Daxil ol" }).click();
    return response;
  });
  expect(headLogin.ok()).toBeTruthy();
  const headers = {
    Authorization: "Bearer " + (await headLogin.json()).accessToken,
  };
  await expect(
    page.getByRole("heading", { name: "Kafedra İdarəetmə Paneli" }),
  ).toBeVisible();
  await openNavigation(page);
  await page.getByRole("button", { name: "İş yükünün bölüşdürülməsi" }).click();
  await page.getByRole("link", { name: "Ümumi baxış", exact: true }).click();
  await expect(
    page.getByRole("heading", { name: "Ümumi baxış" }),
  ).toBeVisible();
  await page
    .getByRole("combobox", { name: "Semestr", exact: true })
    .selectOption("spring");
  await page.getByRole("link", { name: "Tapşırığı aç" }).click();
  const token = async (alias: string) => {
    const res = await loginResponse(() =>
      request.post("/api/v1/auth/login", {
        data: {
          email: alias + "@example.invalid",
          password: process.env.KMS_BROWSER_PASSWORD,
        },
      }),
    );
    expect(res.ok()).toBeTruthy();
    return { Authorization: "Bearer " + (await res.json()).accessToken };
  };
  const other = await token("reviewer");
  const year = await page
    .getByRole("combobox", { name: "Tədris ili", exact: true })
    .inputValue();
  const url = "/api/v1/workload/" + year + "/spring/b";
  const upload = process.env.KMS_FORM2_SAMPLE;
  let rows;
  if (upload) {
    await page.getByLabel("Forma 2 sənədini seç").setInputFiles(upload);
    await page.getByRole("button", { name: "İdxalı saxla" }).click();
    await expect(
      page.getByText("Sənəd idxal edildi.", { exact: false }).first(),
    ).toBeVisible();
    const state = (await (await request.get(url, { headers })).json()).state;
    expect(state.rows.length).toBeGreaterThan(90);
    rows = state.rows.filter(
      (r: { cells: string[] }) =>
        r.cells[3] === "Kompüterin arxitekturası" &&
        ["6326a1", "6326a2"].includes(r.cells[0]),
    );
    expect(rows).toHaveLength(2);
    expect(rows[0].lecture).toBeTruthy();
    expect(rows[1].lecture).toBe(rows[0].lecture);
    expect(
      (
        await request.get(url + "/source/" + state.file.id, { headers: other })
      ).status(),
    ).toBe(404);
    await page.getByRole("button", { name: "Sənədə bax", exact: true }).click();
    await expect(
      page
        .getByRole("dialog")
        .getByRole("button", { name: "Orijinal sənədi endir" }),
    ).toBeVisible();
    await page.keyboard.press("Escape");
  } else {
    rows = ["6326a1", "6326a2"].map((group) => ({
      id: crypto.randomUUID(),
      lecture: "T1-S4",
      source: "Sınaq sətri",
      cells: [
        group,
        "az",
        "30",
        "Kompüterin arxitekturası",
        "45",
        "30",
        "-",
        "15",
        "",
        "",
        "15",
        "",
        "",
        "",
        "",
        "3",
        "1",
        "10",
        "",
        "qurt.",
      ],
    }));
  }
  const version = (await (await request.get(url, { headers })).json()).version;
  const edit = await request.post(url, {
    headers,
    data: { action: "edit", version, rows },
  });
  expect(await edit.text()).not.toContain("Exception");
  expect(edit.ok()).toBeTruthy();
  await page.reload();
  await page
    .getByRole("button", { name: "Məlumatları yoxla", exact: true })
    .click();
  await page.getByRole("button", { name: "Yoxlamanı başlat" }).click();
  await page.getByRole("button", { name: "Forma 6-ya çevir" }).click();
  await page.getByRole("button", { name: "Çevirməni təsdiqlə" }).click();
  await expect(
    page.getByRole("heading", { name: "Forma 6", exact: true }),
  ).toBeVisible();
  const snapshot = await (await request.get(url, { headers })).json();
  expect(
    snapshot.state.six.map((r: { cells: string[] }) => Number(r.cells[30])),
  ).toEqual([56, 26]);
  await expect(
    page.getByRole("button", { name: "Forma 3-ə çevir" }),
  ).toBeDisabled();
  const initial = page.viewportSize()!;
  for (const width of [390, 768, 1440, 1920]) {
    await page.setViewportSize({ width, height: initial.height });
    await expect(page.locator(".wl-scroll").first()).toBeVisible();
    await expectSearchIconSpacing(page.getByRole("textbox", { name: "Cədvəldə axtar" }));
    await expect
      .poll(() =>
        page.evaluate(
          () => document.documentElement.scrollWidth <= window.innerWidth + 1,
        ),
      )
      .toBeTruthy();
  }
  await page.setViewportSize(initial);
  const exportResult = await request.get(url + "/export/6", { headers });
  expect((await exportResult.body()).subarray(0, 2).toString()).toBe("PK");
  const annual = await request.get(url + "/export/annual", { headers });
  expect(annual.ok()).toBeTruthy();
  expect((await annual.body()).subarray(0, 2).toString()).toBe("PK");
  expect(
    (
      await request.post(url, {
        headers,
        data: { version, action: "edit", rows },
      })
    ).status(),
  ).toBe(409);
  const teacher = await token("teacher");
  expect((await request.get(url, { headers: teacher })).status()).toBe(403);
  expect(
    (await (await request.get(url, { headers: other })).json()).state.rows,
  ).toEqual([]);
  const validate = await request.post(url, {
    headers,
    data: { action: "validate6", version: snapshot.version },
  });
  expect(validate.ok()).toBeTruthy();
  const ownTeacher = (
    await (
      await request.get("/api/v1/teachers?employmentStatus=Active", { headers })
    ).json()
  ).items[0].id;
  const allocation = {
    rowId: rows[0].id,
    column: 5,
    hours: 30,
    teacherId: ownTeacher,
  };
  const partial = await request.post(url, {
    headers,
    data: {
      version: snapshot.version + 1,
      action: "trial",
      assignments: [{ ...allocation, hours: 10 }],
    },
  });
  expect(partial.status()).toBe(400);
  await page.goto("/workload/bolgu?term=spring&year=" + year);
  await expectSearchIconSpacing(page.getByRole("textbox", { name: "Fənn axtar" }));
  await page
    .getByRole("button", {
      name: /Kompüterin arxitekturası.*6326a1.*6326a2.*Mühazirə/,
    })
    .click();
  await page
    .getByRole("button", { name: "Təyin et", exact: true })
    .first()
    .click();
  await page
    .getByRole("dialog")
    .getByRole("button", { name: "Təyin et", exact: true })
    .click();
  await page.getByRole("button", { name: "Sınaq bölgüsünü saxla" }).click();
  await expect(
    page.getByRole("status").filter({ hasText: "Sınaq bölgüsü saxlanıldı." }),
  ).toBeVisible();
  await page
    .getByRole("button", { name: "Müəllimlər üzrə", exact: true })
    .click();
  await expect(page.getByText("30 saat", { exact: true })).toBeVisible();
  const trialEdition = await (await request.get(url, { headers })).json();
  const trialState = trialEdition.state;
  expect(trialEdition.history[0].assignedHours).toBe(30);
  expect(trialState.assignments).toHaveLength(1);
  expect(trialState.assignments[0].hours).toBe(30);
  const revised = await request.post(url, {
    headers,
    data: { version: snapshot.version + 2, action: "edit", rows },
  });
  expect((await revised.json()).state.review).toBeTruthy();
  const restored = await request.post(url, {
    headers,
    data: {
      version: snapshot.version + 3,
      action: "restore",
      restoreVersion: snapshot.version,
    },
  });
  expect((await restored.json()).state.review).toBeTruthy();
  await page.goto("/workload/tarixce?term=spring&year=" + year);
  const historySearch = page.getByRole("textbox", { name: "Tarixçədə axtar" });
  await historySearch.fill("sınaq");
  await expectSearchIconSpacing(historySearch);
});
