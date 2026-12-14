"use client";

import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { Crown, CreditCard, Gavel, LayoutGrid, Palette, UserRound, LogIn, LogOut, MessagesSquare, Plus } from "lucide-react";
import type { LucideIcon } from "lucide-react";
import { api } from "@/lib/api";
import { setSession, useSession } from "@/lib/session";
import { useT } from "@/lib/i18n";
import { chatRole, unreadTotal, useConversations } from "@/lib/mock-store";
import { LangSwitch } from "./lang-switch";

/** Navigation drawn as buttons (icon + label, 40 px tall); they stay links so open-in-new-tab and history keep working. */
function NavButton({ href, icon: Icon, label, active, badge }: { href: string; icon: LucideIcon; label: string; active: boolean; badge?: number }) {
  return (
    <Link href={href} aria-current={active ? "page" : undefined}
      className={`relative inline-flex h-10 items-center gap-2 rounded-full px-4 text-[14px] font-medium transition-[background-color,color,transform] duration-200 active:scale-[0.96] ${active ? "bg-ink text-paper shadow-[0_6px_16px_-8px_rgba(14,14,17,0.6)]" : "text-ink-soft hover:bg-white hover:text-ink"}`}>
      <Icon size={17} strokeWidth={1.75} aria-hidden />
      {label}
      {!!badge && <span className="grid h-5 min-w-5 place-items-center rounded-full bg-accent px-1.5 text-[11px] font-semibold tabular-nums text-white" aria-label={`${badge}`}>{badge}</span>}
    </Link>
  );
}

const initials = (name: string) =>
  name.split(/\s+/).map(w => w.match(/\p{L}/u)?.[0] ?? "").filter(Boolean).slice(0, 2).join("").toUpperCase();

export function SiteHeader() {
  const session = useSession();
  const path = usePathname();
  const router = useRouter();
  const t = useT();
  const role = session?.user.role;
  const unread = unreadTotal(useConversations(chatRole(role)));

  const logout = async () => {
    if (session?.refreshToken) await api("/api/auth/logout", { body: { refreshToken: session.refreshToken }, token: null }).catch(() => {});
    setSession(null);
    router.push("/");
  };
  const is = (p: string) => path === p || path.startsWith(p + "/");

  return (
    <header className="glass sticky top-0 z-40 border-b border-white/60 bg-paper/70 backdrop-blur-xl backdrop-saturate-150">
      <div className="mx-auto flex h-[72px] max-w-[1680px] items-center justify-between gap-6 px-10">
        <Link href="/" aria-label={t.nav.home} className="display wide text-[26px] tracking-[-0.03em]">Fashire</Link>
        <nav aria-label={t.nav.menu} className="flex items-center gap-1 rounded-full border border-white/80 bg-paper-deep/60 p-1">
          <NavButton href="/projects" icon={LayoutGrid} label={t.nav.projects} active={is("/projects")} />
          {/* Messages: brands and designers. Payment: brands only; designers get PRO (their own paid services) instead. */}
          {chatRole(role) && <NavButton href="/messages" icon={MessagesSquare} label={t.nav.messages} active={is("/messages")} badge={unread} />}
          {role === "Client" && <NavButton href="/payment" icon={CreditCard} label={t.nav.payment} active={is("/payment")} />}
          {role === "Designer" && <NavButton href="/studio" icon={Palette} label={t.nav.studio} active={is("/studio")} />}
          {role === "Designer" && <NavButton href="/payment?item=pro" icon={Crown} label={t.nav.pro} active={is("/payment")} />}
          {chatRole(role) && <NavButton href="/client" icon={UserRound} label={t.nav.cabinet} active={path === "/client"} />}
          {role === "Admin" && <NavButton href="/admin" icon={Gavel} label={t.admin.nav} active={is("/admin")} />}
        </nav>
        <div className="flex items-center gap-2">
          {(!session || session.user.role === "Client") && (
            <Link href="/client/new" aria-current={is("/client/new") ? "page" : undefined}
              className="inline-flex h-10 items-center gap-2 rounded-full bg-accent px-4 text-[14px] font-medium text-white shadow-[0_8px_20px_-10px_rgba(38,51,232,0.8)] transition-[background-color,transform] duration-200 hover:bg-accent-deep active:scale-[0.96]">
              <Plus size={17} strokeWidth={2} aria-hidden />{t.nav.order}
            </Link>
          )}
          <LangSwitch />
          {session === undefined ? <span className="w-24" /> : session ? (
            <div className="ml-1 flex items-center gap-2 border-l rule pl-3">
              <span className="grid h-10 w-10 place-items-center rounded-full bg-ink text-[13px] font-semibold text-paper" aria-hidden>
                {initials(session.user.fullName)}
              </span>
              <div className="max-w-[160px] leading-tight">
                <div className="truncate text-[14px] font-medium">{session.user.fullName}</div>
                <div className="text-[12px] text-muted">{t.nav.roles[session.user.role]}</div>
              </div>
              <button onClick={logout} aria-label={t.nav.logout} title={t.nav.logout}
                className="grid h-10 w-10 place-items-center rounded-full text-muted transition-[background-color,color,transform] hover:bg-paper-deep hover:text-ink active:scale-[0.94]">
                <LogOut size={17} strokeWidth={1.75} aria-hidden />
              </button>
            </div>
          ) : (
            <Link href="/login" className="inline-flex h-10 items-center gap-2 rounded-full border border-ink px-4 text-[14px] font-medium transition-[background-color,color,transform] duration-200 hover:bg-ink hover:text-paper active:scale-[0.96]">
              <LogIn size={17} strokeWidth={1.75} aria-hidden />{t.nav.login}
            </Link>
          )}
        </div>
      </div>
    </header>
  );
}
