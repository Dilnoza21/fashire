import type { StructuredTz } from "@/lib/types";
import { capitalize, som, workLabel } from "@/lib/format";
import { Eyebrow, Tag } from "./ui";

const LEVELS = ["Oddiy", "O'rta", "Murakkab"] as const;

/** A readable document title: the AI title when it is short, otherwise "Garment: required work". */
export function techPackTitle(tz: StructuredTz): string {
  const tp = tz.techPack;
  if (tz.title.length <= 60 || !tp?.garmentType) return tz.title;
  const work = tp.requiredWork.map(w => workLabel(w).toLowerCase());
  return `${capitalize(tp.garmentType)}${work.length ? `: ${work.join(", ")}` : ""}`;
}

/** A fashion tech pack rendered as a printed spec sheet: header strip, field table, complexity scale, price, open questions. */
export function TechPackSheet({ tz, reference, sketchUrl }: { tz: StructuredTz; reference?: string; sketchUrl?: string | null }) {
  const tp = tz.techPack;
  const ai = tz.source.toLowerCase().includes("claude");
  const rows: [string, React.ReactNode][] = tp ? [
    ["Kiyim turi", capitalize(tp.garmentType)],
    ["Maqsadli guruh", capitalize(tp.targetGroup)],
    ["Siluet", capitalize(tp.silhouette)],
    ["O'lchamlar qatori", tp.sizeRange ?? "—"],
    ["Partiya", tp.quantity ? `${tp.quantity} dona` : "—"],
    ["Matolar", tp.fabrics.length ? tp.fabrics.map(f => `${capitalize(f.name)}${f.composition ? ` (${f.composition})` : ""} — ${f.purpose}`).join("; ") : "—"],
    ["Konstruktiv detallar", tp.constructionDetails.length ? tp.constructionDetails.map(capitalize).join(", ") : "—"],
  ] : [];

  return (
    <article className="animate-rise border border-ink bg-[#fffdfa] shadow-[0_1px_0_#111]">
      <header className="grid grid-cols-[1fr_auto_auto] items-stretch border-b border-ink text-[11px] uppercase tracking-[0.2em]">
        <div className="px-8 py-4 font-medium">Tech pack · qoralama</div>
        <div className="border-l border-ink px-8 py-4">{reference ?? "FSH—DRAFT"}</div>
        <div className="flex items-center gap-2 border-l border-ink bg-accent px-8 py-4 text-paper">
          <span className="h-1.5 w-1.5 rounded-full bg-paper" />{ai ? "Claude AI" : "AI · kalit so'z rejimi"}
        </div>
      </header>

      <div className="grid grid-cols-[1fr_auto] gap-10 border-b rule px-10 py-10">
        <div>
          <Eyebrow>{tz.category}</Eyebrow>
          <h2 className="display mt-3 text-[48px]">{techPackTitle(tz)}</h2>
          <blockquote className="mt-6 max-w-2xl border-l border-line-strong pl-5 text-[15px] italic leading-relaxed text-ink-soft">
            &ldquo;{tz.summary}&rdquo;
          </blockquote>
        </div>
        {sketchUrl && (
          <figure className="w-40">
            <img src={sketchUrl} alt="Referens eskiz" className="aspect-[3/4] w-full border rule object-cover" />
            <figcaption className="eyebrow mt-2 !text-[10px]">Referens</figcaption>
          </figure>
        )}
      </div>

      {tp && (
        <>
          <dl className="stagger">
            {rows.map(([k, v]) => (
              <div key={k} className="grid grid-cols-[240px_1fr] border-b rule">
                <dt className="eyebrow border-r rule px-10 py-4">{k}</dt>
                <dd className={`px-8 py-4 text-[15px] ${v === "—" ? "text-[13px] italic text-muted" : ""}`}>{v === "—" ? "ko'rsatilmagan — pastga qarang" : v}</dd>
              </div>
            ))}
            <div className="grid grid-cols-[240px_1fr] border-b rule">
              <dt className="eyebrow border-r rule px-10 py-4">Kerakli ishlar</dt>
              <dd className="flex flex-wrap gap-2 px-8 py-3.5">{tp.requiredWork.map(w => <Tag key={w} strong>{workLabel(w)}</Tag>)}</dd>
            </div>
          </dl>

          <div className="grid grid-cols-2 border-b rule">
            <section className="border-r rule px-10 py-9">
              <Eyebrow>Murakkablik</Eyebrow>
              <div className="mt-5 flex items-end gap-1.5">
                {LEVELS.map((l, i) => {
                  const on = LEVELS.indexOf(tp.complexity) >= i;
                  return (
                    <div key={l} className="flex-1">
                      <div className={`h-1 transition-colors duration-700 ${on ? "bg-accent" : "bg-line"}`} style={{ transitionDelay: `${300 + i * 150}ms` }} />
                      <div className={`mt-2 text-[11px] uppercase tracking-[0.16em] ${tp.complexity === l ? "text-accent" : "text-muted"}`}>{l}</div>
                    </div>
                  );
                })}
              </div>
              <p className="mt-5 text-[14px] leading-relaxed text-ink-soft">{tp.complexityReason}</p>
            </section>
            <section className="px-10 py-9">
              <Eyebrow>Bozor narxi taxmini</Eyebrow>
              <div className="display mt-4 text-[38px] leading-[1.1] text-accent">
                {tp.estimatedPriceUzsMin != null ? (
                  <><span className="whitespace-nowrap">{som(tp.estimatedPriceUzsMin).replace(" so'm", "")} —</span>{" "}
                    <span className="whitespace-nowrap">{som(tp.estimatedPriceUzsMax)}</span></>
                ) : "Aniqlanmagan"}
              </div>
              <p className="mt-3 text-[14px] leading-relaxed text-ink-soft">{tp.priceReasoning}</p>
            </section>
          </div>

          {tp.missingInfo.length > 0 && (
            <section className="m-10 border-l-2 border-accent bg-accent-wash px-8 py-7">
              <Eyebrow className="!text-accent">Aniqlashtirish kerak · AI o&apos;ylab topmadi</Eyebrow>
              <ol className="mt-4 space-y-2.5">
                {tp.missingInfo.map((m, i) => (
                  <li key={m} className="flex gap-4 text-[15px]">
                    <span className="display w-5 text-accent">{i + 1}</span><span>{m}</span>
                  </li>
                ))}
              </ol>
            </section>
          )}
        </>
      )}

      {!tp && tz.deliverables.length > 0 && (
        <ul className="space-y-2 px-10 py-8 text-[15px]">{tz.deliverables.map(d => <li key={d}>— {d}</li>)}</ul>
      )}

      <footer className="flex items-center justify-between border-t border-ink px-10 py-4 text-[11px] uppercase tracking-[0.2em] text-muted">
        <span>{tz.tags.slice(0, 6).join("  ·  ")}</span>
        <span>{tz.suggestedDeadlineDays ? `Muddat taxmini: ${tz.suggestedDeadlineDays} kun` : "Fashire · AI tech pack"}</span>
      </footer>
    </article>
  );
}
