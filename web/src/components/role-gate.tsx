"use client";

import Link from "next/link";
import { useEffect } from "react";
import { usePathname, useRouter } from "next/navigation";
import { Home, Lock } from "lucide-react";
import type { Role } from "@/lib/types";
import { useSession } from "@/lib/session";
import { useT } from "@/lib/i18n";

/**
 * Signed-in-only screen. Guests go to /login and come back here afterwards; a signed-in role that the
 * screen is not for sees a short explanation instead of an empty page.
 */
export function RoleGate<R extends Role>({ allow, deniedText, children }: { allow: readonly R[]; deniedText: string; children: (role: R) => React.ReactNode }) {
  const session = useSession();
  const router = useRouter();
  const path = usePathname();
  const t = useT();
  useEffect(() => {
    if (session === null) router.replace(`/login?next=${encodeURIComponent(path + location.search)}`);
  }, [session, router, path]);

  if (!session) return <div className="min-h-[60vh]" aria-busy="true" />;
  const role = session.user.role as R;
  if (!allow.includes(role)) {
    return (
      <div className="mx-auto grid min-h-[60vh] max-w-[520px] place-items-center px-6 text-center">
        <div className="msg-in">
          <span className="sheen mx-auto grid h-14 w-14 place-items-center rounded-full"><Lock size={22} strokeWidth={1.75} aria-hidden /></span>
          <p className="mt-6 text-[18px] font-medium">{deniedText}</p>
          <Link href="/" className="mt-8 inline-flex h-12 items-center gap-2 rounded-full bg-ink px-6 text-[15px] font-medium text-paper transition-transform active:scale-[0.97]">
            <Home size={17} aria-hidden />{t.common.toHome}
          </Link>
        </div>
      </div>
    );
  }
  return <>{children(role)}</>;
}
