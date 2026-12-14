"use client";

import { useCallback, useEffect, useState } from "react";
import { errorMessage } from "./api";

/** Tiny data loader: { data, error, loading, reload, setData }. Runs when `enabled` and deps change. */
export function useLoad<T>(fn: () => Promise<T>, deps: unknown[], enabled = true) {
  const [data, setData] = useState<T | undefined>();
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  // eslint-disable-next-line react-hooks/exhaustive-deps
  const run = useCallback(fn, deps);
  const reload = useCallback(async () => {
    setLoading(true); setError(null);
    try { setData(await run()); } catch (e) { setError(errorMessage(e)); } finally { setLoading(false); }
  }, [run]);
  useEffect(() => { if (enabled) void reload(); }, [enabled, reload]);
  return { data, error, loading, reload, setData };
}
