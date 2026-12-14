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
    { href: "/client/new", label: "Buyurtma berish", show: !session || session.user.role === "Client" },
    { href: "/client", label: "Kabinet", show: !!session },
  ];

  return (
    <header className="sticky top-0 z-40 border-b rule bg-paper/90 backdrop-blur-sm">
      <div className="mx-auto flex h-20 max-w-[1680px] items-center justify-between px-10">
        <Link href="/" className="display text-[30px] tracking-[-0.02em]">Fashire</Link>
        <nav className="flex items-center gap-10">
          {nav.filter(n => n.show).map(n => (
            <Link key={n.href} href={n.href}
              className={`eyebrow link-underline pb-0.5 transition-colors hover:text-ink ${path === n.href ? "!text-ink" : ""}`}>
              {n.label}
            </Link>
          ))}
          {session === undefined ? <span className="w-24" /> : session ? (
            <div className="flex items-center gap-6 border-l rule pl-8">
              <div className="text-right leading-tight">
                <div className="text-sm">{session.user.fullName}</div>
                <div className="eyebrow !text-[10px]">{ROLE_LABEL[session.user.role]}</div>
              </div>
              <button onClick={logout} className="eyebrow link-underline hover:text-ink">Chiqish</button>
            </div>
          ) : (
            <Link href="/login" className="eyebrow border border-ink px-5 py-2.5 !text-ink transition-colors hover:bg-ink hover:!text-paper">Kirish</Link>
          )}
        </nav>
      </div>
    </header>
  );
}
