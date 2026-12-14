"use client";

import Link from "next/link";
import { useT } from "@/lib/i18n";

export function SiteFooter() {
  const t = useT();
  return (
    <footer className="relative mt-32 overflow-hidden border-t rule">
      <div aria-hidden className="satin absolute -right-[10%] -top-16 h-72 w-[60%] opacity-45" />
      <div className="relative mx-auto flex max-w-[1680px] items-end justify-between px-10 pb-10 pt-28">
        <span className="display wide text-[56px] leading-none">Fashire</span>
        <span className="flex gap-6 text-[13px] text-muted"><Link href="/credits" className="link-underline">{t.footer.credits}</Link><span>{t.footer.tagline}</span></span>
      </div>
    </footer>
  );
}
