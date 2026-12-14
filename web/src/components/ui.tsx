"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { usePT, useT } from "@/lib/i18n";

type BtnProps = React.ButtonHTMLAttributes<HTMLButtonElement> & { variant?: "primary" | "accent" | "ghost"; busy?: boolean };

/** Pill button: ink, cobalt or silver-sheen fill; presses down to 97% on pointer-down. */
export function Button({ variant = "primary", busy, className = "", children, disabled, ...rest }: BtnProps) {
  const styles = {
    primary: "bg-ink text-paper hover:bg-[#26262c]",
    accent: "bg-accent text-white hover:bg-accent-deep shadow-[0_8px_24px_-12px_rgba(38,51,232,0.7)]",
    ghost: "sheen text-ink hover:border-ink",
  }[variant];
  return (
    <button {...rest} disabled={disabled || busy}
      className={`inline-flex h-12 items-center justify-center gap-3 rounded-full px-7 text-[15px] font-medium transition-[background-color,border-color,transform] duration-200 active:scale-[0.97] active:duration-100 ${busy ? "cursor-wait" : "disabled:cursor-not-allowed disabled:opacity-40"} ${styles} ${className}`}>
      {busy && <span className="h-3 w-3 animate-spin rounded-full border border-current border-t-transparent" />}
      {children}
    </button>
  );
}

export function Eyebrow({ children, className = "" }: { children: React.ReactNode; className?: string }) {
  return <div className={`eyebrow ${className}`}>{children}</div>;
}

export function Container({ children, className = "" }: { children: React.ReactNode; className?: string }) {
  return <div className={`mx-auto max-w-[1680px] px-10 ${className}`}>{children}</div>;
}

/** Calm, full-width error state: never a broken page. */
export function ErrorState({ title, message, onRetry }: { title?: string; message?: string; onRetry?: () => void }) {
  const fallback = useT().common.loadFailed;
  title ??= fallback;
  return (
    <div className="relative animate-fade overflow-hidden rounded-[28px] border rule bg-white/50 py-20 text-center">
      <div aria-hidden className="satin absolute inset-x-0 -bottom-10 h-40 opacity-40" />
      <h2 className="display text-4xl">{title}</h2>
      {message && <p className="mx-auto mt-4 max-w-md text-[15px] text-muted">{message}</p>}
      {onRetry && <RetryButton onRetry={onRetry} />}
    </div>
  );
}

/** Inline notice for form-level errors. */
export function Notice({ children, tone = "accent" }: { children: React.ReactNode; tone?: "accent" | "ok" }) {
  const c = tone === "ok" ? "border-ok/30 text-ok bg-ok-wash" : "border-accent/25 text-accent-deep bg-accent-wash";
  return <div role="status" className={`animate-rise rounded-2xl border px-5 py-4 text-[14px] leading-relaxed ${c}`}>{children}</div>;
}

export function PageLoading({ label }: { label?: string }) {
  const fallback = usePT().ui.loading;
  label ??= fallback;
  return (
    <div className="flex min-h-[50vh] flex-col items-center justify-center gap-6">
      <div className="relative h-px w-48 overflow-hidden bg-line">
        <div className="absolute inset-y-0 w-1/4 animate-scan bg-ink" />
      </div>
      <Eyebrow>{label}</Eyebrow>
    </div>
  );
}

/** The AI "at work" moment: a scanning hairline and a slow cycle of what the model is doing. */
export function AiThinking({ steps, title }: { steps: string[]; title?: string }) {
  const fallback = usePT().ui.aiThinking;
  title ??= fallback;
  const [i, setI] = useState(0);
  useEffect(() => {
    const t = setInterval(() => setI(x => Math.min(x + 1, steps.length - 1)), 650);
    return () => clearInterval(t);
  }, [steps.length]);
  return (
    <div className="relative animate-fade overflow-hidden rounded-[28px] border rule bg-white/60 px-12 py-14">
      <div aria-hidden className="satin absolute -right-20 -top-10 h-56 w-[60%] opacity-50" />
      <div className="relative text-[15px] font-semibold text-accent">{title}</div>
      <div className="relative mt-8 h-px w-full overflow-hidden bg-line">
        <div className="absolute inset-y-0 w-1/4 animate-scan bg-accent" />
      </div>
      <ul className="relative mt-10 space-y-4">
        {steps.map((s, k) => (
          <li key={s} className={`flex items-center gap-4 text-[15px] transition-all duration-500 ${k <= i ? "translate-x-0 opacity-100" : "-translate-x-2 opacity-0"}`}>
            <span className={`h-1.5 w-1.5 rounded-full ${k < i ? "bg-ink" : "bg-accent animate-pulse"}`} />
            <span className={k < i ? "text-muted" : "text-ink"}>{s}</span>
          </li>
        ))}
      </ul>
    </div>
  );
}

/** Thin bordered tag, text only — no coloured badges. */
export function Tag({ children, strong }: { children: React.ReactNode; strong?: boolean }) {
  return (
    <span className={`inline-block rounded-full border px-3 py-1 text-[12px] ${strong ? "border-ink bg-ink text-paper" : "rule bg-white/60 text-ink-soft"}`}>
      {children}
    </span>
  );
}

export function ProMark() {
  return <span className="sheen rounded-full px-2 py-0.5 text-[10px] font-bold tracking-[0.12em]">PRO</span>;
}

export function VerifiedMark({ label }: { label?: string }) {
  const fallback = usePT().ui.verified;
  label ??= fallback;
  return (
    <span className="inline-flex items-center gap-1.5 text-[12px] font-medium text-ok">
      <svg width="12" height="12" viewBox="0 0 12 12" fill="none" aria-hidden><circle cx="6" cy="6" r="5.5" stroke="currentColor" /><path d="M3.5 6.2l1.6 1.6 3.4-3.6" stroke="currentColor" /></svg>
      {label}
    </span>
  );
}

export function TextLink({ href, children }: { href: string; children: React.ReactNode }) {
  return <Link href={href} className="link-underline text-[15px] font-medium">{children} →</Link>;
}

function RetryButton({ onRetry }: { onRetry: () => void }) {
  const t = useT();
  return <Button variant="ghost" className="relative mt-10" onClick={onRetry}>{t.common.retry}</Button>;
}
