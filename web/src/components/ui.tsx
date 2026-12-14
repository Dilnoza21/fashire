"use client";

import Link from "next/link";
import { useEffect, useState } from "react";

type BtnProps = React.ButtonHTMLAttributes<HTMLButtonElement> & { variant?: "primary" | "accent" | "ghost"; busy?: boolean };

/** Editorial button: square corners, uppercase tracking, ink or bordeaux fill. */
export function Button({ variant = "primary", busy, className = "", children, disabled, ...rest }: BtnProps) {
  const styles = {
    primary: "bg-ink text-paper hover:bg-accent",
    accent: "bg-accent text-paper hover:bg-accent-deep",
    ghost: "border border-ink text-ink hover:bg-ink hover:text-paper",
  }[variant];
  return (
    <button {...rest} disabled={disabled || busy}
      className={`inline-flex h-12 items-center justify-center gap-3 px-8 text-[12px] font-medium uppercase tracking-[0.2em] transition-colors duration-300 ${busy ? "cursor-wait" : "disabled:cursor-not-allowed disabled:opacity-40"} ${styles} ${className}`}>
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
export function ErrorState({ title = "Ma'lumotni yuklab bo'lmadi", message, onRetry }: { title?: string; message?: string; onRetry?: () => void }) {
  return (
    <div className="animate-fade border-y rule py-20 text-center">
      <Eyebrow>Uzr</Eyebrow>
      <h2 className="display mt-4 text-4xl">{title}</h2>
      {message && <p className="mx-auto mt-4 max-w-md text-[15px] text-muted">{message}</p>}
      {onRetry && <Button variant="ghost" className="mt-10" onClick={onRetry}>Qayta urinish</Button>}
    </div>
  );
}

/** Inline notice for form-level errors. */
export function Notice({ children, tone = "accent" }: { children: React.ReactNode; tone?: "accent" | "ok" }) {
  const c = tone === "ok" ? "border-ok text-ok bg-ok-wash" : "border-accent text-accent bg-accent-wash";
  return <div className={`animate-rise border-l-2 px-5 py-4 text-[14px] leading-relaxed ${c}`}>{children}</div>;
}

export function PageLoading({ label = "Yuklanmoqda" }: { label?: string }) {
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
export function AiThinking({ steps, title = "AI tahlil qilmoqda" }: { steps: string[]; title?: string }) {
  const [i, setI] = useState(0);
  useEffect(() => {
    const t = setInterval(() => setI(x => Math.min(x + 1, steps.length - 1)), 650);
    return () => clearInterval(t);
  }, [steps.length]);
  return (
    <div className="animate-fade border rule bg-paper px-12 py-16">
      <Eyebrow className="!text-accent">{title}</Eyebrow>
      <div className="relative mt-8 h-px w-full overflow-hidden bg-line">
        <div className="absolute inset-y-0 w-1/4 animate-scan bg-accent" />
      </div>
      <ul className="mt-10 space-y-4">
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
    <span className={`inline-block border px-2.5 py-1 text-[11px] uppercase tracking-[0.14em] ${strong ? "border-ink text-ink" : "rule text-muted"}`}>
      {children}
    </span>
  );
}

export function ProMark() {
  return <span className="border border-ink px-1.5 py-0.5 text-[9px] font-semibold uppercase tracking-[0.2em]">Pro</span>;
}

export function VerifiedMark({ label = "Tasdiqlangan" }: { label?: string }) {
  return (
    <span className="inline-flex items-center gap-1.5 text-[10px] font-medium uppercase tracking-[0.2em] text-ok">
      <svg width="12" height="12" viewBox="0 0 12 12" fill="none" aria-hidden><circle cx="6" cy="6" r="5.5" stroke="currentColor" /><path d="M3.5 6.2l1.6 1.6 3.4-3.6" stroke="currentColor" /></svg>
      {label}
    </span>
  );
}

export function TextLink({ href, children }: { href: string; children: React.ReactNode }) {
  return <Link href={href} className="eyebrow link-underline !text-ink">{children} →</Link>;
}
