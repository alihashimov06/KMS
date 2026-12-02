import { expect, type Locator } from "@playwright/test";

export async function expectControlFeedback(control: Locator) {
  const page = control.page();
  await control.scrollIntoViewIfNeeded();
  await page.mouse.move(0, 0);
  await control.evaluate(el => Promise.all(el.getAnimations().map(animation => animation.finished.catch(() => {}))));
  const rest = await control.evaluate(el => getComputedStyle(el).backgroundColor);
  if (await control.evaluate(el => el.matches("button"))) {
    expect(rest).not.toBe("rgba(0, 0, 0, 0)");
  }
  if (await page.evaluate(() => matchMedia("(hover: hover) and (pointer: fine)").matches)) {
    await control.hover();
    await expect(control).not.toHaveCSS("background-color", rest);
    await page.mouse.move(0, 0);
  } else {
    const box = await control.boundingBox();
    if (!box) throw new Error("Control is outside the viewport");
    const touch = await page.context().newCDPSession(page);
    try {
      await touch.send("Input.dispatchTouchEvent", {
        type: "touchStart", touchPoints: [{ x: box.x + box.width / 2, y: box.y + box.height / 2 }],
      });
      await expect(control).not.toHaveCSS("background-color", rest);
    } finally {
      await touch.send("Input.dispatchTouchEvent", { type: "touchCancel", touchPoints: [] });
      await touch.detach();
    }
  }
  await expect(control).toHaveCSS("background-color", rest);
}
