import Link from "next/link";
import type { DesignerMatch, DesignerProfile } from "@/lib/types";
import { ScoreRing } from "./score-ring";
import { ProMark, Tag, VerifiedMark } from "./ui";
import { tag } from "@/lib/format";
import { usePT } from "@/lib/i18n";

/** One of the AI's top-3 designers: a magazine spread in miniature — works first, then the score, the quote and the facts. */
export function MatchCard({ m, rank, profile }: { m: DesignerMatch; rank: number; profile?: DesignerProfile }) {
  const works = m.topWorkImageUrls.length ? m.topWorkImageUrls : profile?.portfolio.slice(0, 3).map(p => p.imageUrl) ?? [];
  const verified = profile?.portfolio.filter(p => p.isVerifiedWork).length ?? 0;
  const lead = rank === 1;
  const t = usePT().match;

  return (
    <article className={`group flex flex-col overflow-hidden rounded-[26px] border rule bg-white/70 transition-shadow duration-500 hover:shadow-[0_18px_40px_-24px_rgba(17,17,17,0.35)] ${lead ? "border-ink" : "rule"}`}>
      <div className="grid h-[340px] grid-cols-[2fr_1fr] grid-rows-2 gap-px bg-line">
        {[0, 1, 2].map(i => (
          <div key={i} className={`overflow-hidden bg-paper-deep ${i === 0 ? "row-span-2" : ""}`}>
            {works[i] && <img src={works[i]} alt="" className="work-img h-full w-full object-cover group-hover:scale-[1.03]" />}
          </div>
        ))}
      </div>

      <div className="flex flex-1 flex-col px-8 pb-8 pt-7">
        <div className="flex items-start justify-between gap-6">
          <div>
            <div className="eyebrow flex items-center gap-3">
              <span className={lead ? "!text-accent" : ""}>{String(rank).padStart(2, "0")} · {lead ? t.best : t.good}</span>
            </div>
            <h3 className="display mt-3 text-[32px]">{m.fullName}</h3>
            <div className="mt-2 text-[13px] text-muted">{profile ? `${profile.specialization} · ${profile.city}` : " "}</div>
            <div className="mt-3 flex items-center gap-4">
              {m.isPro && <ProMark />}
              {verified > 0 && <VerifiedMark label={t.works(verified)} />}
              {profile && profile.ratingCount > 0 && <span className="text-[12px] text-muted">{profile.rating.toFixed(1)} / 5</span>}
            </div>
          </div>
          <ScoreRing score={m.matchScore} size={lead ? 116 : 100} delay={200 + rank * 180} />
        </div>

        <blockquote className="relative mt-8 border-t rule pt-7">
          <span className="display absolute -top-1 left-0 text-[64px] leading-none text-accent/25">&ldquo;</span>
          <p className="display pl-8 text-[17px] italic leading-[1.5] text-ink-soft">{m.reason}</p>
          <footer className="eyebrow mt-4 pl-8 !text-[10px]">{m.source.toLowerCase().includes("claude") ? t.claude : t.keyword}</footer>
        </blockquote>

        <div className="mt-auto flex flex-wrap gap-2 pt-7">
          {m.matchedSkills.slice(0, 6).map(s => <Tag key={s}>{tag(s)}</Tag>)}
        </div>
        <Link href={`/designers/${m.designerId}`} className="eyebrow link-underline mt-7 self-start !text-ink">{t.portfolio} →</Link>
      </div>
    </article>
  );
}
