"use client";

import { useState } from "react";
import { useParams } from "next/navigation";
import { api } from "@/lib/api";
import { useLoad } from "@/lib/use-load";
import type { DesignerProfile, PortfolioItem } from "@/lib/types";
import { capitalize, tag, workLabel } from "@/lib/format";
import { Container, ErrorState, Eyebrow, PageLoading, ProMark, VerifiedMark } from "@/components/ui";

function Work({ w, i, large }: { w: PortfolioItem; i: number; large: boolean }) {
  return (
    <figure className={`group ${large ? "col-span-2 row-span-2" : ""}`}>
      <div className={`relative overflow-hidden bg-paper-deep ${w.isVerifiedWork ? "outline outline-1 outline-offset-[6px] outline-ok/60" : ""}`}>
        <img src={w.imageUrl} alt={w.title} className={`work-img w-full object-cover group-hover:scale-[1.03] ${large ? "aspect-[4/5]" : "aspect-[3/4]"}`} />
        {w.isVerifiedWork && (
          <div className="absolute left-0 top-0 bg-paper/95 px-4 py-2.5"><VerifiedMark label="Platformada tasdiqlangan ish" /></div>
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
            {w.aiTags.map(t => <span key={t} className="text-[11px] uppercase tracking-[0.14em] text-accent">#{tag(t)}</span>)}
          </div>
        </div>
      </figcaption>
    </figure>
  );
}

function StyleColumn({ title, items }: { title: string; items: string[] }) {
  return (
    <div className="border-t border-ink pt-6">
      <Eyebrow>{title}</Eyebrow>
      {items.length ? (
        <ol className="mt-5 space-y-2">
          {items.map((s, i) => (
            <li key={s} className="display flex items-baseline gap-4 text-[26px] leading-snug">
              <span className="w-6 font-sans text-[11px] text-muted">{i + 1}</span>{capitalize(s)}
            </li>
          ))}
        </ol>
      ) : <p className="mt-5 text-[14px] text-muted">Hali tahlil qilinmagan</p>}
    </div>
  );
}

export default function DesignerPage() {
  const { id } = useParams<{ id: string }>();
  const [onlyVerified, setOnlyVerified] = useState(false);
  const { data: d, error, loading, reload } = useLoad(() => api<DesignerProfile>(`/api/designers/${id}`, { token: null }), [id]);

  if (loading && !d) return <PageLoading />;
  if (error || !d) return <Container className="py-24"><ErrorState title="Profilni ochib bo'lmadi" message={error ?? undefined} onRetry={reload} /></Container>;

  const verified = d.portfolio.filter(p => p.isVerifiedWork);
  const works = [...(onlyVerified ? verified : d.portfolio)].sort((a, b) => Number(b.isVerifiedWork) - Number(a.isVerifiedWork));
  const stats: [string, string][] = [
    ["Bajarilgan buyurtma", String(d.completedOrdersCount)],
    ["Tasdiqlangan ish", String(verified.length)],
    ["Reyting", d.ratingCount ? `${d.rating.toFixed(1)}` : "—"],
    ["Ko'nikma balli", String(d.skillScore)],
  ];

  return (
    <>
      <Container className="pb-20 pt-16">
        <div className="grid grid-cols-12 gap-12">
          <div className="col-span-8 stagger">
            <Eyebrow className="flex items-center gap-4">Dizayner · {d.city} {d.isPro && <ProMark />}</Eyebrow>
            <h1 className="display mt-6 text-[112px] leading-[0.92]">{d.fullName.split(" ").map((p, i) => <span key={i} className="block">{i === 1 ? <em>{p}</em> : p}</span>)}</h1>
            <p className="mt-8 text-[20px] text-ink-soft">{d.specialization}</p>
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
              <Eyebrow className="!text-accent">AI uslub xulosasi</Eyebrow>
              <h2 className="display mt-4 text-[52px] leading-[1.02]">Uslub —<br />ishlarning o&apos;zidan.</h2>
              <p className="mt-6 text-[15px] leading-relaxed text-ink-soft">
                AI har bir portfolio rasmidan ish turi, kiyim, siluet, uslub va texnikalarni aniqlaydi. Platformada tasdiqlangan ishlar ikki barobar og&apos;irlik bilan hisoblanadi.
              </p>
              <p className="eyebrow mt-8">{d.style.analyzedWorks} ta ish tahlil qilindi · {d.style.verifiedWorks} tasi tasdiqlangan</p>
            </div>
            <div className="col-span-8 grid grid-cols-3 gap-10">
              <StyleColumn title="Uslublar" items={d.style.topStyleKeywords.slice(0, 5)} />
              <StyleColumn title="Kiyimlar" items={d.style.topGarmentTypes.slice(0, 5)} />
              <StyleColumn title="Texnikalar" items={d.style.topTechniques.slice(0, 5)} />
            </div>
          </div>
          {d.skills.length > 0 && (
            <div className="mt-16 grid grid-cols-4 gap-x-12 gap-y-5 border-t rule pt-10">
              {d.skills.slice(0, 8).map(s => (
                <div key={s.tag}>
                  <div className="flex justify-between text-[13px]"><span>#{tag(s.tag)}</span><span className="text-muted">{s.verifiedCount ? `${s.verifiedCount} tasdiqlangan` : ""}</span></div>
                  <div className="mt-2 h-px bg-line-strong"><div className="h-px bg-ink" style={{ width: `${Math.min(100, s.score * 10)}%` }} /></div>
                </div>
              ))}
            </div>
          )}
        </Container>
      </section>

      <Container className="py-20">
        <div className="flex items-end justify-between border-b border-ink pb-6">
          <h2 className="display text-[56px]">Portfolio</h2>
          <div className="flex gap-8">
            {[["Barchasi", false, d.portfolio.length], ["Tasdiqlangan", true, verified.length]].map(([label, v, n]) => (
              <button key={String(label)} onClick={() => setOnlyVerified(v as boolean)}
                className={`eyebrow pb-1 transition-colors ${onlyVerified === v ? "border-b border-ink !text-ink" : "hover:!text-ink"}`}>{label} · {n}</button>
            ))}
          </div>
        </div>
        {works.length === 0 ? <p className="py-16 text-muted">Hali ishlar yo&apos;q.</p> : (
          <div key={String(onlyVerified)} className="stagger mt-14 grid grid-cols-4 gap-x-10 gap-y-16">
            {works.map((w, i) => <Work key={w.id} w={w} i={i} large={i === 0} />)}
          </div>
        )}
      </Container>
    </>
  );
}
