import type { Page } from "./models";
import { api } from "./session";

export async function loadPages<T>(path: string, filters: Record<string, string> = {}) {
  const items: T[] = [];
  const params = new URLSearchParams({ ...filters, pageSize: "100" });
  for (let page = 1; ; page++) {
    params.set("page", String(page));
    const result = await api<Page<T>>(path + "?" + params);
    items.push(...result.items);
    if (!result.items.length || items.length >= result.total) return items;
  }
}
