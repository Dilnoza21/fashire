"use client";

import type { Project } from "@/lib/projects";
import { capitalize, tag, workLabel } from "@/lib/format";
import { ProMark, VerifiedMark } from "./ui";
import { useT } from "@/lib/i18n";

/**
 * A project tile. The card itself never moves on hover (so it never slides out from under the pointer);
 * its image and sheen carry the motion. Opens the project sheet.
 */
export function ProjectCard({ p, onOpen, size = "md", rank, glass }: {
  p: Project; onOpen: (p: Project) => void; size?: "md" | "lg" | "square"; rank?: number; glass?: boolean;
}) {
  const { work, designer } = p;
  const t = useT();
  return (
    <button type="button" onClick={() => onOpen(p)} aria-label={`${work.title} — ${designer.fullName}`}
      className={`group flex h-full w-full flex-col justify-start rounded-[26px] text-left outline-offset-4 ${glass ? "glass bg-white/70 p-2.5 pb-4 shadow-[0_20px_50px_-30px_rgba(14,14,17,0.45)] ring-1 ring-white/80 backdrop-blur-xl" : ""}`}>
      <div className="relative overflow-hidden rounded-[22px] bg-paper-deep ring-1 ring-black/5 transition-shadow duration-300 group-hover:shadow-[0_24px_48px_-28px_rgba(14,14,17,0.55)]">
        <img src={work.imageUrl} alt="" loading="lazy" decoding="async"
          className={`work-img w-full object-cover group-hover:scale-[1.035] ${size === "lg" ? "aspect-[4/5]" : size === "square" ? "aspect-square" : "aspect-[3/4]"}`} />
        {/* Satin sheen sweeping across on hover. */}
        <span aria-hidden className="pointer-events-none absolute inset-0 -translate-x-full bg-[linear-gradient(105deg,transparent_35%,rgba(255,255,255,0.55)_50%,transparent_65%)] transition-transform duration-[350ms] ease-out group-hover:translate-x-full" />
        <div className="absolute inset-x-3 top-3 flex items-start justify-between">
          {rank ? <span className="glass rounded-full bg-white/75 px-2.5 py-1 text-[12px] font-semibold tabular-nums backdrop-blur-md">№{rank}</span> : <span />}
          {work.isVerifiedWork && <span className="glass rounded-full bg-white/80 px-2.5 py-1 backdrop-blur-md"><VerifiedMark label={t.common.verified} /></span>}
        </div>
      </div>
      <div className={glass ? "mt-3.5 px-2" : "mt-4 px-1"}>
        <h3 className="text-[17px] font-semibold leading-snug [text-wrap:balance]">{work.title}</h3>
        <div className="mt-1.5 flex items-center gap-2 text-[14px] text-muted">
          <span className="truncate">{designer.fullName}</span>{designer.isPro && <ProMark />}
        </div>
        <div className="mt-2.5 flex flex-wrap gap-x-3 gap-y-1 text-[12px] text-ink-soft">
          {work.style && <span>{capitalize(t.work[work.style.workType] ?? workLabel(work.style.workType))}</span>}
          {work.aiTags.slice(0, 3).map(t => <span key={t} className="text-muted">#{tag(t)}</span>)}
        </div>
      </div>
    </button>
  );
}
