"use client";

import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { api } from "@/lib/api";
import { setSession, useSession } from "@/lib/session";

const ROLE_LABEL = { Client: "Buyurtmachi", Designer: "Dizayner", Admin: "Admin" } as const;

export function SiteHeader() {
  const session = useSession();
  const path = usePathname();
  const router = useRouter();

  const logout = async () => {
    if (session?.refreshToken) await api("/api/auth/logout", { body: { refreshToken: session.refreshToken }, token: null }).catch(() => {});
    setSession(null);
    router.push("/");
  };

  const nav = [
    { href: "/projects", label: "Loyihalar", show: true },
    { href: "/client/new", label: "Buyurtma berish", show: !session || session.user.role === "Client" },
    { href: "/client", label: "Kabinet", show: !!session },
  ];

  return (
    <header className="glass sticky top-0 z-40 border-b border-white/60 bg-paper/70 backdrop-blur-xl backdrop-saturate-150">
      <div className="mx-auto flex h-[72px] max-w-[1680px] items-center justify-between px-10">
        <Link href="/" className="display wide text-[26px] tracking-[-0.03em]">Fashire</Link>
        <nav className="flex items-center gap-2">
          {nav.filter(n => n.show).map(n => {
            const active = n.href === "/client" ? path === "/client" : path.startsWith(n.href);
            return (
              <Link key={n.href} href={n.href} aria-current={active ? "page" : undefined}
                className={`rounded-full px-4 py-2 text-[14px] font-medium transition-colors duration-200 ${active ? "bg-ink text-paper" : "text-ink-soft hover:bg-paper-deep hover:text-ink"}`}>
                {n.label}
              </Link>
            );
          })}
          {session === undefined ? <span className="w-24" /> : session ? (
            <div className="ml-4 flex items-center gap-4 border-l rule pl-6">
              <div className="text-right leading-tight">
                <div className="text-[14px] font-medium">{session.user.fullName}</div>
                <div className="text-[12px] text-muted">{ROLE_LABEL[session.user.role]}</div>
              </div>
              <button onClick={logout} className="rounded-full px-3 py-2 text-[14px] text-muted transition-colors hover:bg-paper-deep hover:text-ink">Chiqish</button>
            </div>
          ) : (
            <Link href="/login" className="ml-3 rounded-full border border-ink px-5 py-2 text-[14px] font-medium transition-colors duration-200 hover:bg-ink hover:text-paper">Kirish</Link>
          )}
        </nav>
      </div>
    </header>
  );
}
