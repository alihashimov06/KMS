import { QueryClient } from "@tanstack/react-query";
import { useSyncExternalStore } from "react";

export const cache = new QueryClient({
  defaultOptions: { queries: { retry: false, refetchOnWindowFocus: false } },
});
type State = "loading" | "signedIn" | "guest" | "offline";
let state: State = "loading";
let access = "";
let generation = 0;
let tokenRevision = 0;
let refreshing: Promise<void> | undefined;
const listeners = new Set<() => void>();
const accountChanges = new BroadcastChannel("kms-account");
accountChanges.onmessage = () => clear();
function publish(next: State) {
  state = next;
  listeners.forEach((fn) => fn());
}
function subscribe(fn: () => void) {
  listeners.add(fn);
  return () => {
    listeners.delete(fn);
  };
}
export function useSession() {
  return useSyncExternalStore(subscribe, () => state);
}

export class ApiError extends Error {
  constructor(readonly status: number, readonly detail?: string) {
    super(String(status));
  }
}
function clear() {
  generation++;
  access = "";
  cache.clear();
  publish("guest");
}
async function sessionPost(path: string, body?: object) {
  return fetch("/api/v1/auth/" + path, {
    keepalive: path === "logout",
    method: "POST",
    credentials: "same-origin",
    headers: body
      ? { "Content-Type": "application/json" }
      : { "X-KMS-CSRF": "1" },
    body: body ? JSON.stringify(body) : undefined,
  });
}
export async function passwordRequest(path: "forgot-password" | "reset-password", body: object) {
  const response = await sessionPost(path, body);
  if (!response.ok) throw new ApiError(response.status);
}
async function readToken(response: Response) {
  if (!response.ok) throw new ApiError(response.status);
  const data: { accessToken: string } = await response.json();
  return data.accessToken;
}
async function cookieOperation<T>(fn: () => Promise<T>) {
  return navigator.locks ? navigator.locks.request("kms-session", fn) : fn();
}
function refresh() {
  if (refreshing) return refreshing;
  const started = generation;
  refreshing = cookieOperation(async () => {
    if (started !== generation) throw new ApiError(401);
    const response = await sessionPost("refresh");
    if (response.status === 401 && started === generation) clear();
    const token = await readToken(response);
    if (started !== generation) throw new ApiError(401);
    access = token;
    tokenRevision++;
    publish("signedIn");
  }).finally(() => {
    refreshing = undefined;
  });
  return refreshing;
}
export async function restore() {
  publish("loading");
  try {
    await refresh();
  } catch {
    if (!access && state !== "guest") publish("offline");
  }
}
export async function login(email: string, password: string) {
  await cookieOperation(async () => {
    const token = await readToken(
      await sessionPost("login", { email, password }),
    );
    generation++;
    cache.clear();
    accountChanges.postMessage("login");
    access = token;
    publish("signedIn");
  });
}
export async function logout() {
  await cookieOperation(async () => {
    const response = await sessionPost("logout");
    if (!response.ok) throw new ApiError(response.status);
    clear();
    accountChanges.postMessage("logout");
  });
}
export async function apiResponse(
  path: string,
  method = "GET",
  body?: FormData | object,
): Promise<Response> {
  const started = generation;
  const token = access;
  const revision = tokenRevision;
  const send = (bearer: string) =>
    fetch("/api/v1/" + path, {
      method,
      credentials: "same-origin",
      headers: {
        Authorization: "Bearer " + bearer,
        ...(body && !(body instanceof FormData)
          ? { "Content-Type": "application/json" }
          : {}),
      },
      body: body instanceof FormData ? body : JSON.stringify(body),
    });
  let response = await send(token);
  if (response.status === 401 && started === generation) {
    if (revision === tokenRevision) await refresh();
    if (started !== generation) throw new ApiError(401);
    response = await send(access);
    if (response.status === 401 && started === generation) clear();
  }
  if (started !== generation) throw new ApiError(401);
  if (!response.ok) {
    const detail = path.startsWith("workload/") && response.headers.get("content-type")?.includes("text/plain")
      ? (await response.text()).slice(0,600) : undefined;
    throw new ApiError(response.status, detail);
  }
  return response;
}
export async function api<T>(
  path: string,
  method = "GET",
  body?: FormData | object,
): Promise<T> {
  const response = await apiResponse(path, method, body);
  return response.status === 204 ? (undefined as T) : response.json();
}
export function errorText(error: unknown) {
  if (error instanceof ApiError) {
    if (error.status === 403) return "Bu məlumatı görmək üçün icazəniz yoxdur.";
    if (error.status === 401)
      return "Giriş məlumatları düzgün deyil və ya sessiya bitib.";
    if (error.status === 429)
      return "Sorğu həddi dolub. Bir qədər sonra yenidən cəhd edin.";
    return "Sorğunu tamamlamaq mümkün olmadı.";
  }
  return "Serverlə əlaqə qurulmadı. Bağlantını yoxlayın.";
}

