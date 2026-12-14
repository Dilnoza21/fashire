"use client";

import { Check, ChevronDown, Globe } from "lucide-react";
import { useEffect, useRef, useState } from "react";
import { LANGS, useLang, useT, type Lang } from "@/lib/i18n";

/**
 * One language button; the options drop down beneath it. Opens from its top-right corner (160 ms), closes faster
 * (120 ms). Arrow keys move, Enter picks, Esc closes and returns focus to the button.
 */
export function LangSwitch() {
  const { lang, setLang } = useLang();
  const t = useT();
  const [open, setOpen] = useState(false);
  const [mounted, setMounted] = useState(false);
  const root = useRef<HTMLDivElement>(null);
  const btn = useRef<HTMLButtonElement>(null);
  const items = useRef<(HTMLButtonElement | null)[]>([]);

  useEffect(() => {
    if (open) { setMounted(true); return; }
    const id = setTimeout(() => setMounted(false), 120);
    return () => clearTimeout(id);
  }, [open]);

  useEffect(() => {
    if (!open) return;
    const i = LANGS.findIndex(l => l.code === lang);
    requestAnimationFrame(() => items.current[i]?.focus());
    const away = (e: PointerEvent) => { if (!root.current?.contains(e.target as Node)) setOpen(false); };
    document.addEventListener("pointerdown", away);
    return () => document.removeEventListener("pointerdown", away);
  }, [open, lang]);

  const pick = (l: Lang) => { setLang(l); setOpen(false); btn.current?.focus(); };
  const onKey = (e: React.KeyboardEvent) => {
    const i = items.current.findIndex(el => el === document.activeElement);
    const move = (n: number) => { e.preventDefault(); items.current[(n + LANGS.length) % LANGS.length]?.focus(); };
    if (e.key === "ArrowDown") move(i + 1);
    else if (e.key === "ArrowUp") move(i - 1);
    else if (e.key === "Home") move(0);
    else if (e.key === "End") move(LANGS.length - 1);
    else if (e.key === "Escape") { e.preventDefault(); setOpen(false); btn.current?.focus(); }
    else if (e.key === "Tab") setOpen(false);
  };

  return (
    <div ref={root} className="relative" onKeyDown={onKey}>
      <button ref={btn} type="button" onClick={() => setOpen(o => !o)} aria-haspopup="menu" aria-expanded={open} aria-label={`${t.nav.language}: ${lang.toUpperCase()}`}
        onKeyDown={e => { if (e.key === "ArrowDown" && !open) { e.preventDefault(); setOpen(true); } }}
        className={`inline-flex h-10 items-center gap-1.5 rounded-full px-3 text-[14px] font-semibold transition-[background-color,transform] duration-200 active:scale-[0.96] ${open ? "bg-ink text-paper" : "text-ink hover:bg-paper-deep"}`}>
        <Globe size={17} strokeWidth={1.75} aria-hidden />
        <span className="w-6 text-center tabular-nums">{lang.toUpperCase()}</span>
        <ChevronDown size={15} strokeWidth={2} aria-hidden className={`transition-transform duration-200 ${open ? "rotate-180" : ""}`} />
      </button>
      {(open || mounted) && (
        <div role="menu" aria-label={t.nav.language}
          className={`absolute right-0 top-[calc(100%+8px)] z-50 w-52 origin-top-right rounded-[18px] border border-white/80 bg-white/90 p-1.5 shadow-[0_22px_44px_-20px_rgba(14,14,17,0.45)] backdrop-blur-xl
            transition-[opacity,transform] motion-reduce:transform-none ${open ? "translate-y-0 scale-100 opacity-100 duration-[160ms] ease-[cubic-bezier(0.16,1,0.3,1)] starting:-translate-y-1 starting:scale-[0.96] starting:opacity-0" : "pointer-events-none -translate-y-1 scale-[0.96] opacity-0 duration-[120ms] ease-in"}`}>
          {LANGS.map((l, i) => {
            const on = l.code === lang;
            return (
              <button key={l.code} ref={el => { items.current[i] = el; }} role="menuitemradio" aria-checked={on} tabIndex={-1} onClick={() => pick(l.code)}
                className={`flex w-full items-center gap-3 rounded-[12px] px-3 py-2.5 text-left text-[14px] outline-none transition-colors duration-150 focus-visible:bg-paper-deep ${on ? "font-semibold" : "hover:bg-paper-deep"}`}>
                <span className={`grid h-7 w-9 place-items-center rounded-full text-[12px] font-semibold ${on ? "bg-ink text-paper" : "bg-paper-deep text-ink-soft"}`}>{l.code.toUpperCase()}</span>
                <span className="flex-1">{l.native}</span>
                {on && <Check size={16} strokeWidth={2} className="text-accent" aria-hidden />}
              </button>
            );
          })}
        </div>
      )}
    </div>
  );
}
