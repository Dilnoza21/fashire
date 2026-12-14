"use client";

import { getSession, setSession } from "./session";
import type { AuthResponse } from "./types";

export const API_URL = (process.env.NEXT_PUBLIC_API_URL ?? "http://localhost:5000").replace(/\/$/, "");

export class ApiError extends Error {
  constructor(message: string, public status: number, public code?: string, public network = false) { super(message); }
}

interface Options { method?: string; body?: unknown; form?: FormData; token?: string | null; retry?: boolean }

/** Fetch wrapper: JSON in/out, Bearer token from the session, one silent refresh on 401, readable Uzbek errors. */
export async function api<T>(path: string, opts: Options = {}): Promise<T> {
  const session = getSession();
  const token = opts.token === undefined ? session?.accessToken : opts.token;
  const headers: Record<string, string> = {};
  if (token) headers.Authorization = `Bearer ${token}`;
  if (opts.body !== undefined) headers["Content-Type"] = "application/json";

  let res: Response;
  try {
    res = await fetch(API_URL + path, {
      method: opts.method ?? (opts.body !== undefined || opts.form ? "POST" : "GET"),
      headers, body: opts.form ?? (opts.body !== undefined ? JSON.stringify(opts.body) : undefined), cache: "no-store",
    });
  } catch {
    throw new ApiError("Server bilan aloqa yo'q. Backend ishga tushirilganini tekshiring.", 0, "network", true);
  }

  if (res.status === 401 && opts.token === undefined && session?.refreshToken && opts.retry !== false) {
    if (await refresh(session.refreshToken)) return api<T>(path, { ...opts, retry: false });
  }

  const text = await res.text();
  const data = text ? safeJson(text) : null;
  if (!res.ok) {
    const p = (data ?? {}) as { detail?: string; title?: string; code?: string };
    const fallback = res.status === 403 ? "Bu amal uchun ruxsat yo'q" : res.status === 404 ? "Topilmadi" : "Xatolik yuz berdi";
    throw new ApiError(p.detail || p.title || fallback, res.status, p.code);
  }
  return data as T;
}

async function refresh(refreshToken: string): Promise<boolean> {
  try {
    const res = await fetch(`${API_URL}/api/auth/refresh`, {
      method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify({ refreshToken }),
    });
    if (!res.ok) { setSession(null); return false; }
    setSession((await res.json()) as AuthResponse);
    return true;
  } catch { return false; }
}

function safeJson(text: string): unknown { try { return JSON.parse(text); } catch { return null; } }

export const errorMessage = (e: unknown) => (e instanceof Error ? e.message : "Kutilmagan xatolik");

/** Keeps short AI calls on screen long enough for the loading state to be read (they can return in a few ms). */
export async function withMinDuration<T>(p: Promise<T>, ms = 1400): Promise<T> {
  const [r] = await Promise.all([p, new Promise(res => setTimeout(res, ms))]);
  return r;
}
