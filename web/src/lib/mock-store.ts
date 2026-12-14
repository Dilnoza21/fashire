"use client";

import { useSyncExternalStore } from "react";
import { initialConversations, type MockConversation } from "./mock";

/** Demo conversations shared by the header badge and /messages; kept in sessionStorage, never sent anywhere. */
const KEY = "fashire.mock.conversations.v1";
let state: MockConversation[] | null = null;
const listeners = new Set<() => void>();

function load(): MockConversation[] {
  if (state) return state;
  try { const raw = sessionStorage.getItem(KEY); state = raw ? JSON.parse(raw) : initialConversations(); }
  catch { state = initialConversations(); }
  return state!;
}

export function updateConversations(fn: (cs: MockConversation[]) => MockConversation[]) {
  state = fn(load());
  try { sessionStorage.setItem(KEY, JSON.stringify(state)); } catch { /* private mode: keep in memory */ }
  listeners.forEach(l => l());
}

const subscribe = (l: () => void) => { listeners.add(l); return () => listeners.delete(l); };
export const useConversations = () => useSyncExternalStore(subscribe, load, () => null);
export const unreadTotal = (cs: MockConversation[] | null) => (cs ?? []).reduce((n, c) => n + c.unread, 0);
