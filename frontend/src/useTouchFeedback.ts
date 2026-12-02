import { useEffect } from "react";

// Touch browsers can delay :active until release while determining whether a tap is a scroll.
export function useTouchFeedback() {
  useEffect(() => {
    let pressed: Element | null = null;
    function clear() {
      pressed?.removeAttribute("data-touch-pressed");
      pressed = null;
    }
    function press(event: PointerEvent) {
      if (event.pointerType !== "touch" || !event.isPrimary) return;
      clear();
      if (event.target instanceof Element) {
        pressed = event.target.closest('button:enabled, a[href], input[type="file"]:enabled');
        pressed?.setAttribute("data-touch-pressed", "");
      }
    }
    function release(event: PointerEvent) {
      if (event.pointerType === "touch" && event.isPrimary) clear();
    }
    const controller = new AbortController();
    const options = { capture: true, passive: true, signal: controller.signal };
    document.addEventListener("pointerdown", press, options);
    document.addEventListener("pointerup", release, options);
    document.addEventListener("pointercancel", release, options);
    window.addEventListener("blur", clear, { signal: controller.signal });
    return () => { controller.abort(); clear(); };
  }, []);
}
