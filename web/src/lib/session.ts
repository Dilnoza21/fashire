"use client";

import { useSyncExternalStore } from "react";
import type { AuthResponse, User } from "./types";

export interface Session { accessToken: string; refreshToken: string; user: User }

const KEY = "fashire.session";
const listeners = new Set<() => void>();
let cached: Session | null | undefined;

function read(): Session | null {
  if (typeof window === "undefined") return null;
  if (cached !== undefined) return cached;
  try { cached = JSON.parse(localStorage.getItem(KEY) ?? "null"); } catch { cached = null; }
  return cached ?? null;
}

export function getSession(): Session | null { return read(); }

export function setSession(auth: AuthResponse | Session | null) {
  cached = auth ? { accessToken: auth.accessToken, refreshToken: auth.refreshToken, user: auth.user } : null;
  if (cached) localStorage.setItem(KEY, JSON.stringify(cached)); else localStorage.removeItem(KEY);
  listeners.forEach(l => l());
}

function subscribe(l: () => void) {
  listeners.add(l);
  const onStorage = (e: StorageEvent) => { if (e.key === KEY) { cached = undefined; l(); } };
  window.addEventListener("storage", onStorage);
  return () => { listeners.delete(l); window.removeEventListener("storage", onStorage); };
}

/** Current session; `undefined` during server render / before hydration, so pages can wait instead of redirecting. */
export function useSession(): Session | null | undefined {
  return useSyncExternalStore(subscribe, read, () => undefined);
}
