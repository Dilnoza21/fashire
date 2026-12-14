"use client";

import { useEffect, useRef, useState } from "react";
import Link from "next/link";
import type { Project } from "@/lib/projects";
import { capitalize, shortDate, tag, workLabel } from "@/lib/format";
import { ProMark, VerifiedMark } from "./ui";
import { ArrowUpRight, X } from "lucide-react";
import { useT } from "@/lib/i18n";

/**
 * Project detail as a side sheet: enters from the right (320 ms) and leaves the same way, faster (220 ms).
 * Esc, the scrim and the close button dismiss it; focus moves in and returns to the card.
 */
export function ProjectSheet({ project, onClose }: { project: Project | null; onClose: () => void }) {
  const t = useT();
  const [shown, setShown] = useState<Project | null>(project);
  const [open, setOpen] = useState(false);
  const closeRef = useRef<HTMLButtonElement>(null);
  const returnTo = useRef<HTMLElement | null>(null);

  useEffect(() => {
    if (project) {
      if (!shown) returnTo.current = document.activeElement as HTMLElement;
      setShown(project);
    } else if (shown) {
      setOpen(false);
      const t = setTimeout(() => { setShown(null); returnTo.current?.focus({ preventScroll: true }); }, 220);
      return () => clearTimeout(t);
    }
  }, [project]); // eslint-disable-line react-hooks/exhaustive-deps

  // Mount off-screen first, then slide in on the next frame so the transition has a start state.
  useEffect(() => {
    if (!shown || !project) return;
    let r2 = 0;
    const r1 = requestAnimationFrame(() => { r2 = requestAnimationFrame(() => setOpen(true)); });
    return () => { cancelAnimationFrame(r1); cancelAnimationFrame(r2); };
  }, [shown, project]);
  useEffect(() => { if (open) closeRef.current?.focus({ preventScroll: true }); }, [open]);

  useEffect(() => {
    if (!shown) return;
    const onKey = (e: KeyboardEvent) => { if (e.key === "Escape") onClose(); };
    document.addEventListener("keydown", onKey);
    const prev = document.body.style.overflow; document.body.style.overflow = "hidden";
    return () => { document.removeEventListener("keydown", onKey); document.body.style.overflow = prev; };
  }, [shown, onClose]);

  if (!shown) return null;
  const { work, designer } = shown;
  const style = work.style;

  return (
    <div className="fixed inset-0 z-50" role="dialog" aria-modal="true" aria-labelledby="sheet-title">
      <div onClick={onClose} className={`absolute inset-0 bg-ink/30 backdrop-blur-[2px] transition-opacity ${open ? "opacity-100 duration-300" : "opacity-0 duration-200"}`} />
      <aside className={`absolute inset-y-3 right-3 flex w-[min(620px,calc(100vw-24px))] flex-col overflow-hidden rounded-[28px] bg-paper shadow-[0_30px_80px_-30px_rgba(14,14,17,0.6)]
        transition-[transform,opacity] motion-reduce:transform-none ${open ? "translate-x-0 opacity-100 duration-[320ms] ease-[cubic-bezier(0.16,1,0.3,1)]" : "translate-x-[104%] opacity-0 duration-[220ms] ease-in"}`}>
        <div className="flex items-center justify-between px-7 pb-3 pt-5">
          <span className="text-[14px] text-muted">{designer.fullName}</span>
          <button ref={closeRef} onClick={onClose} aria-label={t.common.close}
            className="sheen grid h-10 w-10 place-items-center rounded-full transition-transform active:scale-95">
            <X size={17} strokeWidth={1.75} aria-hidden />
          </button>
        </div>
        <div className="flex-1 overflow-y-auto px-7 pb-8">
          <div className="overflow-hidden rounded-[22px] bg-paper-deep">
            <img src={work.imageUrl} alt={work.title} className="aspect-[4/3] w-full object-cover" />
          </div>
          <div className="mt-6 flex flex-wrap items-center gap-3">
            {work.isVerifiedWork && <VerifiedMark label={t.sheet.verified} />}
            <span className="text-[13px] text-muted">{shortDate(work.createdAt)}</span>
          </div>
          <h2 id="sheet-title" className="display mt-3 text-[34px] [text-wrap:balance]">{work.title}</h2>
          {work.description && <p className="mt-4 max-w-[60ch] text-[16px] leading-relaxed text-ink-soft">{work.description}</p>}

          {style && (
            <dl className="mt-8 grid grid-cols-2 gap-px overflow-hidden rounded-[18px] border rule bg-line">
              {([[t.sheet.workType, t.work[style.workType] ?? workLabel(style.workType)], [t.sheet.garment, style.garmentType], [t.sheet.silhouette, style.silhouette], [t.sheet.technique, style.techniques.slice(0, 2).join(", ")]] as const)
                .filter(([, v]) => v).map(([k, v]) => (
                  <div key={k} className="bg-paper px-5 py-4"><dt className="text-[12px] text-muted">{k}</dt><dd className="mt-1 text-[15px] font-medium">{capitalize(v)}</dd></div>
                ))}
            </dl>
          )}
          <div className="mt-6 flex flex-wrap gap-2">
            {work.aiTags.map(a => <span key={a} className="rounded-full bg-accent-wash px-3 py-1 text-[13px] text-accent-deep">#{tag(a)}</span>)}
          </div>
          {style && style.styleKeywords.length > 0 && <p className="mt-4 text-[14px] text-muted">{t.sheet.ai}: {style.styleKeywords.join(", ")}</p>}
        </div>
        <div className="flex items-center justify-between gap-4 border-t rule bg-white/60 px-7 py-5">
          <div className="min-w-0">
            <div className="flex items-center gap-2 font-semibold">{designer.fullName}{designer.isPro && <ProMark />}</div>
            <div className="truncate text-[13px] text-muted">{designer.specialization}{designer.ratingCount ? ` · ${designer.rating.toFixed(1)}/5` : ""}</div>
          </div>
          <Link href={`/designers/${designer.id}`} className="inline-flex h-11 shrink-0 items-center gap-2 rounded-full bg-ink px-6 text-[14px] font-medium text-paper transition-transform active:scale-[0.97]">
            {t.sheet.portfolio}<ArrowUpRight size={17} strokeWidth={1.75} aria-hidden />
          </Link>
        </div>
      </aside>
    </div>
  );
}
