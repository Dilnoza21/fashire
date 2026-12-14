"use client";

import { useState } from "react";
import Link from "next/link";
import { useParams } from "next/navigation";
import { useSession } from "@/lib/session";
import { api } from "@/lib/api";
import { useLoad } from "@/lib/use-load";
import type { DesignerProfile, PortfolioItem } from "@/lib/types";
import { capitalize, tag, workLabel } from "@/lib/format";
import { Container, ErrorState, Eyebrow, PageLoading, ProMark, VerifiedMark } from "@/components/ui";
import { usePT } from "@/lib/i18n";

function Work({ w, i, large }: { w: PortfolioItem; i: number; large: boolean }) {
  const t = usePT().designer;
  return (
    <figure className={`group ${large ? "col-span-2 row-span-2" : ""}`}>
      <div className={`relative overflow-hidden bg-paper-deep ${w.isVerifiedWork ? "outline outline-1 outline-offset-[6px] outline-ok/60" : ""}`}>
        <img src={w.imageUrl} alt={w.title} className={`work-img w-full object-cover group-hover:scale-[1.03] ${large ? "aspect-[4/5]" : "aspect-[3/4]"}`} />
        {w.isVerifiedWork && (
          <div className="absolute left-0 top-0 bg-paper/95 px-4 py-2.5"><VerifiedMark label={t.verifiedWork} /></div>
        )}
      </div>
      <figcaption className="mt-5 grid grid-cols-[auto_1fr] gap-x-5">
        <span className="display text-[15px] text-muted">{String(i + 1).padStart(2, "0")}</span>
        <div>
          <h3 className={`display leading-tight ${large ? "text-[30px]" : "text-[21px]"}`}>{w.title}</h3>
          {w.style && (
            <p className="mt-2 text-[13px] text-muted">
              {[workLabel(w.style.workType), w.style.garmentType, w.style.silhouette].filter(Boolean).map(x => capitalize(x)).join(" · ")}
            </p>
          )}
          <div className="mt-3 flex flex-wrap gap-x-3 gap-y-1">
            {w.aiTags.map(t => <span key={t} className="text-[11px] text-accent">#{tag(t)}</span>)}
          </div>
        </div>
      </figcaption>
    </figure>
  );
}

function StyleColumn({ title, items }: { title: string; items: string[] }) {
  const t = usePT().designer;
  return (
    <div className="border-t rule pt-6">
      <Eyebrow>{title}</Eyebrow>
      {items.length ? (
        <ol className="mt-5 space-y-2">
          {items.map((s, i) => (
            <li key={s} className="display flex items-baseline gap-4 text-[26px] leading-snug">
              <span className="w-6 font-sans text-[11px] text-muted">{i + 1}</span>{capitalize(s)}
            </li>
          ))}
        </ol>
      ) : <p className="mt-5 text-[14px] text-muted">{t.notAnalyzed}</p>}
    </div>
  );
}

export default function DesignerPage() {
  const { id } = useParams<{ id: string }>();
  const [onlyVerified, setOnlyVerified] = useState(false);
  const t = usePT().designer;
  const studio = usePT().studio.title;
  const own = useSession()?.user.id === id;
  const { data: d, error, loading, reload } = useLoad(() => api<DesignerProfile>(`/api/designers/${id}`, { token: null }), [id]);

  if (loading && !d) return <PageLoading />;
  if (error || !d) return <Container className="py-24"><ErrorState title={t.openFailed} message={error ?? undefined} onRetry={reload} /></Container>;

  const verified = d.portfolio.filter(p => p.isVerifiedWork);
  const works = [...(onlyVerified ? verified : d.portfolio)].sort((a, b) => Number(b.isVerifiedWork) - Number(a.isVerifiedWork));
  const stats: [string, string][] = [
    [t.completed, String(d.completedOrdersCount)],
    [t.verified, String(verified.length)],
    [t.rating, d.ratingCount ? `${d.rating.toFixed(1)}` : "—"],
    [t.skill, String(d.skillScore)],
  ];

  return (
    <>
      <Container className="pb-20 pt-16">
        <div className="grid grid-cols-12 gap-12">
          <div className="col-span-8 stagger">
            <h1 className="display text-[112px] leading-[0.92]">{d.fullName.split(" ").map((p, i) => <span key={i} className="block">{i === 1 ? <em>{p}</em> : p}</span>)}</h1>
            <p className="mt-8 flex items-center gap-3 text-[20px] text-ink-soft">{d.specialization} · {d.city} {d.isPro && <ProMark />}</p>
            {own && <Link href="/studio?tab=profile" className="link-underline mt-5 inline-block text-[15px] font-medium">{studio} →</Link>}
          </div>
          <div className="col-span-4 flex flex-col justify-end">
            <p className="display text-[22px] italic leading-relaxed text-ink-soft">{d.bio}</p>
            <dl className="mt-10 grid grid-cols-2 border-t rule">
              {stats.map(([k, v], i) => (
                <div key={k} className={`border-b rule py-5 ${i % 2 ? "pl-6" : "border-r pr-6"}`}>
                  <dd className="display text-[40px] leading-none">{v}</dd>
                  <dt className="eyebrow mt-2">{k}</dt>
                </div>
              ))}
            </dl>
          </div>
        </div>
      </Container>

      <section className="border-y rule bg-paper-deep">
        <Container className="py-20">
          <div className="grid grid-cols-12 gap-12">
            <div className="col-span-4">
              <Eyebrow className="!text-accent">{t.ai}</Eyebrow>
              <h2 className="display mt-4 text-[52px] leading-[1.02]">{t.h2a}<br />{t.h2b}</h2>
              <p className="mt-6 text-[15px] leading-relaxed text-ink-soft">
                {t.aiBody}
              </p>
              <p className="eyebrow mt-8">{t.analyzed(d.style.analyzedWorks, d.style.verifiedWorks)}</p>
            </div>
            <div className="col-span-8 grid grid-cols-3 gap-10">
              <StyleColumn title={t.styles} items={d.style.topStyleKeywords.slice(0, 5)} />
              <StyleColumn title={t.garments} items={d.style.topGarmentTypes.slice(0, 5)} />
              <StyleColumn title={t.techniques} items={d.style.topTechniques.slice(0, 5)} />
            </div>
          </div>
          {d.skills.length > 0 && (
            <div className="mt-16 grid grid-cols-4 gap-x-12 gap-y-5 border-t rule pt-10">
              {d.skills.slice(0, 8).map(s => (
                <div key={s.tag}>
                  <div className="flex justify-between text-[13px]"><span>#{tag(s.tag)}</span><span className="text-muted">{s.verifiedCount ? t.skillVerified(s.verifiedCount) : ""}</span></div>
                  <div className="mt-2 h-px bg-line-strong"><div className="h-px bg-ink" style={{ width: `${Math.min(100, s.score * 10)}%` }} /></div>
                </div>
              ))}
            </div>
          )}
        </Container>
      </section>

      <Container className="py-20">
        <div className="flex items-end justify-between border-b rule pb-6">
          <h2 className="display text-[56px]">Portfolio</h2>
          <div className="flex gap-8">
            {[[t.all, false, d.portfolio.length], [t.onlyVerified, true, verified.length]].map(([label, v, n]) => (
              <button key={String(label)} onClick={() => setOnlyVerified(v as boolean)}
                className={`eyebrow pb-1 transition-colors ${onlyVerified === v ? "border-b rule !text-ink" : "hover:!text-ink"}`}>{label} · {n}</button>
            ))}
          </div>
        </div>
        {works.length === 0 ? <p className="py-16 text-muted">{t.noWorks}</p> : (
          <div key={String(onlyVerified)} className="stagger mt-14 grid grid-cols-4 gap-x-10 gap-y-16">
            {works.map((w, i) => <Work key={w.id} w={w} i={i} large={i === 0} />)}
          </div>
        )}
      </Container>
    </>
  );
}
