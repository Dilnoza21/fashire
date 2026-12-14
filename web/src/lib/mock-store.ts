"use client";

import { useCallback, useSyncExternalStore } from "react";
import { initialConversations, type MockConversation } from "./mock";

/**
 * Demo conversations shared by the header badge and /messages, one set per role (a brand and a designer
 * see the same deals from opposite sides). Kept in sessionStorage, never sent anywhere.
 */
export type ChatRole = "Client" | "Designer";
const key = (r: ChatRole) => `fashire.mock.conversations.v2.${r}`;
const state: Partial<Record<ChatRole, MockConversation[]>> = {};
const listeners = new Set<() => void>();

function load(r: ChatRole): MockConversation[] {
  if (state[r]) return state[r]!;
  try { const raw = sessionStorage.getItem(key(r)); state[r] = raw ? JSON.parse(raw) : initialConversations(r); }
  catch { state[r] = initialConversations(r); }
  return state[r]!;
}

export function updateConversations(r: ChatRole, fn: (cs: MockConversation[]) => MockConversation[]) {
  state[r] = fn(load(r));
  try { sessionStorage.setItem(key(r), JSON.stringify(state[r])); } catch { /* private mode: keep in memory */ }
  listeners.forEach(l => l());
}

const subscribe = (l: () => void) => { listeners.add(l); return () => listeners.delete(l); };
/** Conversations for a role; null for no role (guests, admins) or during server render. */
export function useConversations(r: ChatRole | null): MockConversation[] | null {
  const get = useCallback(() => (r ? load(r) : null), [r]);
  return useSyncExternalStore(subscribe, get, () => null);
}
export const unreadTotal = (cs: MockConversation[] | null) => (cs ?? []).reduce((n, c) => n + c.unread, 0);
export const chatRole = (role: string | undefined): ChatRole | null => (role === "Client" || role === "Designer" ? role : null);
