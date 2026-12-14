import type { StructuredTz } from "@/lib/types";
import { amount, capitalize, som, workLabel } from "@/lib/format";
import { usePT } from "@/lib/i18n";

/** The API sends complexity as the Uzbek level name; its index picks the label in the current language. */
const LEVELS = ["Oddiy", "O'rta", "Murakkab"] as const;

/** A readable title: the AI title when it is short, otherwise "Garment: required work". */
export function techPackTitle(tz: StructuredTz): string {
  const tp = tz.techPack;
  if (tz.title.length <= 60 || !tp?.garmentType) return tz.title;
  const work = tp.requiredWork.map(w => workLabel(w).toLowerCase());
  return `${capitalize(tp.garmentType)}: ${work.join(", ")}`;
}

/**
 * The AI design brief: a satin-edged panel of garment attributes, the work needed, complexity, a price range
 * and the open questions the AI refused to guess.
 */
export function TechPackSheet({ tz, sketchUrl }: { tz: StructuredTz; reference?: string; sketchUrl?: string | null }) {
  const tp = tz.techPack;
  const t = usePT().techPack;
  const pcs = usePT().ui.pcs;
  const ai = tz.source.toLowerCase().includes("claude");
  const attrs: [string, string | null][] = tp ? [
    [t.garment, capitalize(tp.garmentType)],
    [t.target, tp.targetGroup ? capitalize(tp.targetGroup) : null],
    [t.silhouette, tp.silhouette ? capitalize(tp.silhouette) : null],
    [t.sizes, tp.sizeRange],
    [t.batch, tp.quantity ? pcs(tp.quantity) : null],
    [t.fabric, tp.fabrics.length ? tp.fabrics.map(f => capitalize(f.name)).join(", ") : null],
  ] : [];
  const level = tp ? LEVELS.indexOf(tp.complexity) : -1;

  return (
    <article className="relative animate-rise overflow-hidden rounded-[32px] border border-white bg-white/70 shadow-[0_30px_70px_-40px_rgba(14,14,17,0.45)]">
      <div aria-hidden className="satin absolute -right-40 -top-28 h-64 w-[46%] opacity-45" />
      <div className="relative grid grid-cols-[1fr_auto] gap-8 px-10 pb-8 pt-9">
        <div>
          <span className="inline-flex items-center gap-2 rounded-full bg-accent-wash px-3 py-1 text-[13px] font-medium text-accent-deep">
            <span className="h-1.5 w-1.5 rounded-full bg-accent" />{ai ? t.claude : t.keyword}
          </span>
          <h2 className="display mt-5 max-w-[20ch] text-[40px] [text-wrap:balance]">{techPackTitle(tz)}</h2>
          <p className="mt-4 max-w-[62ch] text-[15px] leading-relaxed text-muted">&ldquo;{tz.summary}&rdquo;</p>
        </div>
        {sketchUrl && <img src={sketchUrl} alt={t.sketch} className="h-44 w-36 rounded-2xl object-cover ring-1 ring-black/5" />}
      </div>

      {tp && (
        <div className="relative space-y-3 px-4 pb-4">
          <dl className="stagger grid grid-cols-3 gap-3">
            {attrs.map(([k, v]) => (
              <div key={k} className={`rounded-[20px] px-5 py-4 ${v ? "bg-paper" : "border border-dashed border-line-strong"}`}>
                <dt className="text-[13px] text-muted">{k}</dt>
                <dd className={`mt-1 text-[18px] font-semibold ${v ? "" : "font-normal text-muted"}`}>{v ?? t.unknown}</dd>
              </div>
            ))}
          </dl>

          <div className="grid grid-cols-[1.1fr_1fr] gap-3">
            <div className="rounded-[20px] bg-paper px-6 py-5">
              <div className="text-[13px] text-muted">{t.work}</div>
              <div className="mt-3 flex flex-wrap gap-2">
                {tp.requiredWork.map(w => <span key={w} className="rounded-full bg-ink px-3.5 py-1.5 text-[14px] text-paper">{workLabel(w)}</span>)}
              </div>
              {tp.constructionDetails.length > 0 && <p className="mt-4 text-[14px] text-ink-soft">{t.details}: {tp.constructionDetails.join(", ")}</p>}
              <div className="mt-6 text-[13px] text-muted">{t.complexity}</div>
              <div className="mt-2 inline-flex rounded-full bg-white p-1 ring-1 ring-black/5" role="img" aria-label={`${t.complexity}: ${level >= 0 ? t.levels[level] : tp.complexity}`}>
                {t.levels.map((l, i) => (
                  <span key={l} className={`rounded-full px-4 py-1.5 text-[14px] transition-colors duration-300 ${i === level ? "bg-ink text-paper" : i < level ? "text-ink" : "text-muted"}`}>{l}</span>
                ))}
              </div>
              <p className="mt-3 text-[14px] leading-relaxed text-ink-soft">{tp.complexityReason}</p>
            </div>
            <div className="flex flex-col justify-between rounded-[20px] bg-ink px-6 py-5 text-paper">
              <div className="text-[13px] text-paper/60">{t.price}</div>
              <div className="display mt-3 text-[34px] leading-[1.08]">
                {tp.estimatedPriceUzsMin != null ? <><span className="whitespace-nowrap">{amount(tp.estimatedPriceUzsMin)} –</span><br /><span className="whitespace-nowrap">{som(tp.estimatedPriceUzsMax)}</span></> : t.noPrice}
              </div>
              <p className="mt-4 text-[13px] leading-relaxed text-paper/65">{tp.priceReasoning}</p>
            </div>
          </div>

          {tp.missingInfo.length > 0 && (
            <div className="rounded-[20px] border border-accent/20 bg-accent-wash px-6 py-5">
              <div className="text-[15px] font-semibold text-accent-deep">{t.clarify}</div>
              <p className="mt-1 text-[13px] text-accent-deep/75">{t.clarifyNote}</p>
              <ul className="mt-4 grid grid-cols-2 gap-x-8 gap-y-2.5">
                {tp.missingInfo.map(m => (
                  <li key={m} className="flex gap-3 text-[15px]">
                    <svg width="16" height="16" viewBox="0 0 16 16" aria-hidden className="mt-0.5 shrink-0 text-accent"><circle cx="8" cy="8" r="7.25" fill="none" stroke="currentColor" /><path d="M8 4.5v7M4.5 8h7" stroke="currentColor" /></svg>
                    {m}
                  </li>
                ))}
              </ul>
            </div>
          )}
        </div>
      )}
      {!tp && tz.deliverables.length > 0 && <ul className="relative space-y-2 px-10 pb-8 text-[15px]">{tz.deliverables.map(d => <li key={d}>— {d}</li>)}</ul>}
    </article>
  );
}
