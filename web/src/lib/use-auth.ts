"use client";

import { useEffect } from "react";
import { useRouter } from "next/navigation";
import { useSession } from "./session";
import type { Role } from "./types";

/** Redirects to /login when there is no session (or the role is wrong). Returns the session once known. */
export function useRequireAuth(roles?: Role[]) {
  const session = useSession();
  const router = useRouter();
  useEffect(() => {
    if (session === null || (session && roles && !roles.includes(session.user.role))) {
      router.replace(`/login?next=${encodeURIComponent(location.pathname + location.search)}`);
    }
  }, [session, roles, router]);
  return session && (!roles || roles.includes(session.user.role)) ? session : undefined;
}
