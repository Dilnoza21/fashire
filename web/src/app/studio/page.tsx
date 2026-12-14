"use client";

import { Suspense, useEffect, useRef, useState } from "react";
import Link from "next/link";
import { usePathname, useSearchParams } from "next/navigation";
import { ArrowUpRight, Check, ImagePlus, Images, LoaderCircle, Sparkles, Trash2, UserRound } from "lucide-react";
import type { LucideIcon } from "lucide-react";
import { api, errorMessage } from "@/lib/api";
import { setSession, useSession } from "@/lib/session";
import { useLoad } from "@/lib/use-load";
import { usePT } from "@/lib/i18n";
import { capitalize, tag, workLabel } from "@/lib/format";
import type { DesignerProfile, PortfolioItem } from "@/lib/types";
import { Button, Container, ErrorState, Notice, PageLoading, ProMark, VerifiedMark } from "@/components/ui";
import { RoleGate } from "@/components/role-gate";

type Tab = "works" | "style" | "profile";
const TABS: { key: Tab; icon: LucideIcon }[] = [{ key: "works", icon: Images }, { key: "style", icon: Sparkles }, { key: "profile", icon: UserRound }];
/** The tagging job usually finishes in about a second; the AI step stays on screen long enough to be seen. */
const SCAN_MS = 2600;
const MAX_BYTES = 10 * 1024 * 1024;
const input = "mt-2 w-full rounded-2xl border border-line bg-white/70 px-4 py-2.5 text-[16px] outline-none transition-colors placeholder:text-muted focus:border-ink";
const newestFirst = (a: PortfolioItem, b: PortfolioItem) => +new Date(b.createdAt) - +new Date(a.createdAt);

// ---------------------------------------------------------------- portfolio

function AddWork({ onAdded }: { onAdded: (w: PortfolioItem) => void }) {
  const t = usePT().studio;
  const picker = useRef<HTMLInputElement>(null);
  const [file, setFile] = useState<{ f: File; url: string } | null>(null);
  const [title, setTitle] = useState("");
  const [desc, setDesc] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [over, setOver] = useState(false);

  useEffect(() => () => { if (file) URL.revokeObjectURL(file.url); }, [file]);

  const pick = (f?: File) => {
    if (!f) return;
    if (!/^image\/(jpe?g|png|webp|gif)$/i.test(f.type)) { setError(t.badType); return; }
    if (f.size > MAX_BYTES) { setError(t.tooBig); return; }
    setError(null);
    setFile({ f, url: URL.createObjectURL(f) });
  };

  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!file) { picker.current?.click(); return; }
    if (!title.trim()) { setError(t.needTitle); return; }
    setBusy(true); setError(null);
    const form = new FormData();
    form.append("File", file.f, file.f.name);
    form.append("Title", title.trim());
    form.append("Description", desc.trim());
    try {
      onAdded(await api<PortfolioItem>("/api/portfolio", { form }));
      setFile(null); setTitle(""); setDesc("");
    } catch (err) { setError(errorMessage(err)); }
    finally { setBusy(false); }
  };

  return (
    <form onSubmit={submit} className="rounded-[28px] border rule bg-white/70 p-6 shadow-[0_24px_60px_-40px_rgba(14,14,17,0.45)]">
      <h2 className="display text-[30px] leading-tight">{t.add}</h2>
      <p className="mt-2 text-[14px] leading-relaxed text-ink-soft">{t.addLead}</p>

      <input ref={picker} type="file" hidden accept="image/jpeg,image/png,image/webp,image/gif" onChange={e => { pick(e.target.files?.[0]); e.target.value = ""; }} />
      <button type="button" onClick={() => picker.current?.click()}
        onDragOver={e => { e.preventDefault(); setOver(true); }} onDragLeave={() => setOver(false)}
        onDrop={e => { e.preventDefault(); setOver(false); pick(e.dataTransfer.files[0]); }}
        className={`group relative mt-5 flex aspect-[4/3] w-full flex-col items-center justify-center overflow-hidden rounded-[20px] border border-dashed text-muted transition-[border-color,background-color,color] duration-200 hover:border-ink hover:text-ink ${over ? "border-accent bg-accent-wash text-accent" : "border-line-strong"}`}>
        {file ? (
          <>
            <img src={file.url} alt="" className="absolute inset-0 h-full w-full animate-fade object-cover" />
            <span className="absolute bottom-3 right-3 rounded-full bg-paper/90 px-3 py-1.5 text-[12px] font-medium text-ink opacity-0 transition-opacity duration-200 group-hover:opacity-100 group-focus-visible:opacity-100">{t.change}</span>
          </>
        ) : (
          <>
            <ImagePlus size={30} strokeWidth={1.4} aria-hidden />
            <span className="mt-3 text-[14px]">{t.drop}</span>
            <span className="mt-1 text-[11px] text-muted">{t.formats}</span>
          </>
        )}
      </button>

      <label className="mt-5 block"><span className="text-[13px] font-medium">{t.workTitle}</span>
        <input value={title} onChange={e => setTitle(e.target.value)} placeholder={t.workTitlePh} maxLength={120} className={input} /></label>
      <label className="mt-4 block"><span className="text-[13px] font-medium">{t.desc}</span>
        <textarea rows={3} value={desc} onChange={e => setDesc(e.target.value)} placeholder={t.descPh} maxLength={600} className={`${input} resize-none`} /></label>
      {error && <div className="mt-4"><Notice>{error}</Notice></div>}
      <Button type="submit" variant="accent" busy={busy} className="mt-5 h-13 w-full">
        {!busy && <Sparkles size={17} strokeWidth={1.8} aria-hidden />}{t.upload}
      </Button>
    </form>
  );
}

function Facts({ w }: { w: PortfolioItem }) {
  const t = usePT().studio;
  const s = w.style;
  if (!s) return null;
  const rows: [string, string][] = [
    [t.garment, s.garmentType ? capitalize(s.garmentType) : ""],
    [t.silhouette, s.silhouette ? capitalize(s.silhouette) : ""],
    [t.styleKw, s.styleKeywords.map(capitalize).join(", ")],
    [t.techniques, s.techniques.map(capitalize).join(", ")],
  ];
  return (
    <dl className="stagger mt-4 space-y-2 rounded-2xl bg-accent-wash/70 px-4 py-3.5 text-[13px]">
      {rows.filter(([, v]) => v).map(([k, v]) => (
        <div key={k} className="grid grid-cols-[88px_1fr] gap-3"><dt className="text-accent-deep/70">{k}</dt><dd className="text-accent-deep">{v}</dd></div>
      ))}
    </dl>
  );
}

function WorkCard({ w, scanning, fresh, onRemoved }: { w: PortfolioItem; scanning: boolean; fresh: boolean; onRemoved: (id: string) => void }) {
  const t = usePT().studio;
  const [confirm, setConfirm] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const failed = !scanning && w.aiStatus === "Failed";

  const remove = async () => {
    setBusy(true); setError(null);
    try { await api(`/api/portfolio/${w.id}`, { method: "DELETE" }); onRemoved(w.id); }
    catch (e) { setError(errorMessage(e)); setBusy(false); setConfirm(false); }
  };

  return (
    <article id={`work-${w.id}`} className={`group relative animate-rise scroll-mt-28 rounded-[24px] bg-white/70 p-3 transition-shadow duration-300 ${fresh && !scanning ? "ring-2 ring-accent shadow-[0_20px_44px_-28px_rgba(38,51,232,0.55)]" : "ring-1 ring-black/5"}`}>
      <div className="relative aspect-[4/5] overflow-hidden rounded-[18px] bg-paper-deep">
        <img src={w.imageUrl} alt={w.title} className={`work-img h-full w-full object-cover transition-[filter] duration-500 ${scanning ? "saturate-50" : ""}`} />
        {scanning && (
          <div className="absolute inset-0 animate-fade bg-ink/20" aria-hidden>
            <div className="ai-sweep absolute inset-x-0 top-0 h-1/3 bg-gradient-to-b from-transparent via-white/45 to-transparent" />
          </div>
        )}
        <div className="absolute left-2.5 top-2.5 flex flex-wrap gap-1.5">
          {scanning && <span role="status" className="inline-flex items-center gap-1.5 rounded-full bg-ink/85 px-3 py-1.5 text-[12px] font-medium text-paper backdrop-blur-sm"><Sparkles size={13} className="ai-pulse" aria-hidden />{t.analysing}</span>}
          {fresh && !scanning && !failed && <span role="status" className="pop-in inline-flex items-center gap-1.5 rounded-full bg-accent px-3 py-1.5 text-[12px] font-medium text-white"><Check size={13} strokeWidth={2.4} aria-hidden />{t.analysed}</span>}
          {w.isVerifiedWork && <span className="rounded-full bg-paper/95 px-3 py-1.5"><VerifiedMark /></span>}
        </div>
        {!w.isVerifiedWork && !confirm && (
          <button onClick={() => setConfirm(true)} aria-label={`${t.remove}: ${w.title}`}
            className="absolute right-2.5 top-2.5 grid h-9 w-9 place-items-center rounded-full bg-paper/90 text-ink opacity-0 transition-[opacity,background-color,color] duration-200 hover:bg-accent hover:text-white focus-visible:opacity-100 group-hover:opacity-100">
            <Trash2 size={16} strokeWidth={1.8} aria-hidden />
          </button>
        )}
        {confirm && (
          <div className="absolute inset-0 flex animate-fade flex-col items-center justify-center gap-4 bg-paper/92 px-6 text-center backdrop-blur-[2px]">
            <p className="text-[15px] font-medium">{t.confirmRemove}</p>
            <div className="flex gap-2">
              <button onClick={remove} disabled={busy} className="inline-flex h-10 items-center gap-2 rounded-full bg-accent px-4 text-[14px] font-medium text-white transition-transform active:scale-[0.96] disabled:opacity-60">
                {busy ? <LoaderCircle size={15} className="animate-spin" aria-hidden /> : <Trash2 size={15} aria-hidden />}{t.yesRemove}
              </button>
              <button onClick={() => setConfirm(false)} disabled={busy} className="h-10 rounded-full border border-line-strong px-4 text-[14px] transition-colors hover:border-ink">{t.cancel}</button>
            </div>
          </div>
        )}
      </div>

      <div className="px-2 pb-2 pt-4">
        <h3 className="text-[16px] font-semibold leading-snug [text-wrap:balance]">{w.title}</h3>
        {scanning ? (
          <div className="mt-3 space-y-2" aria-hidden>
            <div className="h-6 w-2/3 animate-pulse rounded-full bg-paper-deep" />
            <div className="h-4 w-1/2 animate-pulse rounded-full bg-paper-deep" />
          </div>
        ) : failed ? (
          <p className="mt-2 text-[13px] text-muted">{t.failed}</p>
        ) : (
          <div className={fresh ? "animate-rise" : ""}>
            {w.style && (
              <div className="mt-3 flex flex-wrap items-center gap-2">
                <span className="rounded-full bg-ink px-3 py-1 text-[12px] text-paper">{workLabel(w.style.workType)}</span>
                <span className="text-[13px] text-muted">{[w.style.garmentType, w.style.silhouette].filter(Boolean).map(capitalize).join(" · ")}</span>
              </div>
            )}
            {w.aiTags.length > 0 && <div className="mt-2.5 flex flex-wrap gap-x-3 gap-y-1">{w.aiTags.map(x => <span key={x} className="text-[12px] text-accent">#{tag(x)}</span>)}</div>}
            {fresh && <Facts w={w} />}
          </div>
        )}
        {error && <div className="mt-3"><Notice>{error}</Notice></div>}
      </div>
    </article>
  );
}

function WorksPanel({ works, fresh, now, onAdded, onRemoved }: {
  works: PortfolioItem[]; fresh: Record<string, number>; now: number; onAdded: (w: PortfolioItem) => void; onRemoved: (id: string) => void;
}) {
  const t = usePT().studio;
  return (
    <div className="grid grid-cols-12 gap-10">
      <aside className="col-span-4 self-start lg:sticky lg:top-28"><AddWork onAdded={onAdded} /></aside>
      <section className="col-span-8">
        {works.length === 0 ? (
          <div className="grid min-h-[420px] place-items-center rounded-[28px] border border-dashed border-line-strong px-12 text-center">
            <div><Images size={34} strokeWidth={1.3} className="mx-auto text-muted" aria-hidden /><p className="display mt-5 max-w-sm text-[24px] italic leading-snug text-ink-soft">{t.empty}</p></div>
          </div>
        ) : (
          <div className="grid grid-cols-2 gap-6 xl:grid-cols-3">
            {works.map(w => (
              <WorkCard key={w.id} w={w} fresh={w.id in fresh} scanning={w.aiStatus === "Pending" || (fresh[w.id] ?? 0) > now} onRemoved={onRemoved} />
            ))}
          </div>
        )}
      </section>
    </div>
  );
}

// ---------------------------------------------------------------- AI style

function Column({ title, items }: { title: string; items: string[] }) {
  const t = usePT().studio;
  return (
    <div className="rounded-[22px] bg-white/70 px-6 py-5 ring-1 ring-black/5">
      <h3 className="text-[13px] font-medium text-muted">{title}</h3>
      {items.length ? (
        <ol className="mt-3 space-y-1.5">
          {items.map((s, i) => (
            <li key={s} className="flex items-baseline gap-3"><span className="w-4 text-[11px] tabular-nums text-muted">{i + 1}</span><span className="display text-[22px] leading-snug">{capitalize(s)}</span></li>
          ))}
        </ol>
      ) : <p className="mt-3 text-[14px] text-muted">{t.none}</p>}
    </div>
  );
}

function StylePanel({ d }: { d: DesignerProfile }) {
  const t = usePT().studio;
  const missing = Math.max(0, 3 - d.portfolio.length);
  return (
    <div className="grid grid-cols-12 gap-10">
      <div className="col-span-4">
        <h2 className="display text-[44px] leading-[1.02] [text-wrap:balance]">{t.styleH}</h2>
        <p className="mt-5 text-[15px] leading-relaxed text-ink-soft">{t.styleLead}</p>
        <p className="mt-4 text-[13px] text-muted">{t.analysedOf(d.style.analyzedWorks, d.style.verifiedWorks)}</p>
        <div className="mt-8 flex gap-4 rounded-[22px] border border-accent/20 bg-accent-wash px-5 py-4">
          <Sparkles size={20} strokeWidth={1.6} className="mt-0.5 shrink-0 text-accent" aria-hidden />
          <p className="text-[14px] leading-relaxed text-accent-deep">{t.matchingNote}</p>
        </div>
        {missing > 0 && <p className="mt-4 text-[14px] font-medium text-accent-deep">{t.fewWorks(missing)}</p>}
      </div>
      <div className="col-span-8 space-y-6">
        {d.style.topWorkTypes.length > 0 && (
          <div>
            <h3 className="text-[13px] font-medium text-muted">{t.workTypes}</h3>
            <div className="mt-3 flex flex-wrap gap-2">{d.style.topWorkTypes.map(w => <span key={w} className="rounded-full bg-ink px-4 py-2 text-[14px] text-paper">{workLabel(w)}</span>)}</div>
          </div>
        )}
        <div className="stagger grid grid-cols-3 gap-4">
          <Column title={t.styles} items={d.style.topStyleKeywords.slice(0, 5)} />
          <Column title={t.garments} items={d.style.topGarmentTypes.slice(0, 5)} />
          <Column title={t.techniques} items={d.style.topTechniques.slice(0, 5)} />
        </div>
        {d.skills.length > 0 && (
          <div className="rounded-[22px] bg-white/70 px-6 py-5 ring-1 ring-black/5">
            <h3 className="text-[13px] font-medium text-muted">{t.skills}</h3>
            <div className="mt-4 grid grid-cols-2 gap-x-10 gap-y-4">
              {d.skills.slice(0, 8).map(s => (
                <div key={s.tag}>
                  <div className="flex justify-between text-[13px]"><span>#{tag(s.tag)}</span><span className="tabular-nums text-muted">{s.score.toFixed(1)}</span></div>
                  <div className="mt-1.5 h-1 overflow-hidden rounded-full bg-paper-deep"><div className="h-full rounded-full bg-ink transition-[width] duration-700" style={{ width: `${Math.min(100, s.score * 10)}%` }} /></div>
                </div>
              ))}
            </div>
          </div>
        )}
      </div>
    </div>
  );
}

// ---------------------------------------------------------------- profile

function ProfilePanel({ d, onSaved }: { d: DesignerProfile; onSaved: (p: Pick<DesignerProfile, "fullName" | "specialization" | "city" | "bio">) => void }) {
  const t = usePT().studio;
  const [f, setF] = useState({ fullName: d.fullName, specialization: d.specialization, city: d.city, bio: d.bio });
  const [busy, setBusy] = useState(false);
  const [saved, setSaved] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const dirty = f.fullName !== d.fullName || f.specialization !== d.specialization || f.city !== d.city || f.bio !== d.bio;
  const set = (k: keyof typeof f) => (e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement>) => { setSaved(false); setF(x => ({ ...x, [k]: e.target.value })); };

  const save = async (e: React.FormEvent) => {
    e.preventDefault();
    const body = { fullName: f.fullName.trim(), specialization: f.specialization.trim(), city: f.city.trim(), bio: f.bio.trim() };
    if (!body.fullName) return;
    setBusy(true); setError(null);
    try { await api("/api/designers/me", { method: "PUT", body }); onSaved(body); setF(body); setSaved(true); }
    catch (err) { setError(errorMessage(err)); }
    finally { setBusy(false); }
  };

  const words = (f.fullName.trim() || "—").split(/\s+/);
  return (
    <div className="grid grid-cols-12 gap-10">
      <form onSubmit={save} className="col-span-6 rounded-[28px] border rule bg-white/70 p-8">
        <h2 className="display text-[34px] leading-tight">{t.profileH}</h2>
        <p className="mt-2 text-[14px] text-ink-soft">{t.profileLead}</p>
        <div className="mt-6 space-y-5">
          <label className="block"><span className="text-[13px] font-medium">{t.name}</span><input required value={f.fullName} onChange={set("fullName")} maxLength={80} className={input} /></label>
          <div className="grid grid-cols-[1.4fr_1fr] gap-4">
            <label className="block"><span className="text-[13px] font-medium">{t.spec}</span><input value={f.specialization} onChange={set("specialization")} placeholder={t.specPh} maxLength={80} className={input} /></label>
            <label className="block"><span className="text-[13px] font-medium">{t.city}</span><input value={f.city} onChange={set("city")} maxLength={40} className={input} /></label>
          </div>
          <label className="block">
            <span className="flex justify-between text-[13px] font-medium">{t.bio}<span className="font-normal tabular-nums text-muted">{f.bio.length} / 600</span></span>
            <textarea rows={5} value={f.bio} onChange={set("bio")} placeholder={t.bioPh} maxLength={600} className={`${input} resize-none leading-relaxed`} />
          </label>
        </div>
        {error && <div className="mt-5"><Notice>{error}</Notice></div>}
        <div className="mt-6 flex items-center gap-4">
          <Button type="submit" busy={busy} disabled={!dirty || !f.fullName.trim()}>{t.save}</Button>
          {saved && <span role="status" className="inline-flex animate-fade items-center gap-1.5 text-[14px] font-medium text-ok"><Check size={16} strokeWidth={2.2} aria-hidden />{t.saved}</span>}
        </div>
      </form>

      <aside className="col-span-6 self-start">
        <p className="text-[13px] font-medium text-muted">{t.preview}</p>
        <div className="relative mt-3 overflow-hidden rounded-[28px] border border-white bg-white/60 p-9 shadow-[0_30px_70px_-44px_rgba(14,14,17,0.5)]">
          <div aria-hidden className="satin absolute -right-32 -top-24 h-56 w-[60%] opacity-40" />
          <h3 className="display relative text-[52px] leading-[0.95]">{words.map((p, i) => <span key={i} className="block">{i === 1 ? <em>{p}</em> : p}</span>)}</h3>
          <p className="relative mt-5 flex items-center gap-3 text-[16px] text-ink-soft">{[f.specialization, f.city].filter(x => x.trim()).join(" · ") || "—"} {d.isPro && <ProMark />}</p>
          {f.bio.trim() && <p className="display relative mt-6 text-[19px] italic leading-relaxed text-ink-soft">{f.bio}</p>}
        </div>
      </aside>
    </div>
  );
}

// ---------------------------------------------------------------- page

function Studio({ id }: { id: string }) {
  const t = usePT().studio;
  const session = useSession();
  const path = usePathname();
  const q = useSearchParams().get("tab");
  // Local state answers the click at once; the URL follows without a server round trip.
  const [tab, setTab] = useState<Tab>(q === "style" || q === "profile" ? q : "works");
  const { data: d, error, reload, setData } = useLoad(() => api<DesignerProfile>(`/api/designers/${id}`), [id]);
  const [fresh, setFresh] = useState<Record<string, number>>({});
  const [now, setNow] = useState(() => Date.now());
  const tabs = useRef<(HTMLButtonElement | null)[]>([]);

  const works = [...(d?.portfolio ?? [])].sort(newestFirst);
  const pending = works.some(w => w.aiStatus === "Pending");
  const scanning = Object.values(fresh).some(at => at > now);

  // While AI reads a new work: refresh its status and keep the scan on screen for at least SCAN_MS.
  useEffect(() => {
    if (!pending && !scanning) return;
    const timer = setInterval(async () => {
      setNow(Date.now());
      if (!pending) return;
      try {
        const mine = await api<PortfolioItem[]>("/api/portfolio/my");
        setData(p => p && { ...p, portfolio: mine });
      } catch { /* keep polling */ }
    }, 700);
    return () => clearInterval(timer);
  }, [pending, scanning, setData]);

  // Once the AI is done, pull the refreshed style summary and skills.
  const wasBusy = useRef(false);
  useEffect(() => {
    if (pending || scanning) { wasBusy.current = true; return; }
    if (!wasBusy.current) return;
    wasBusy.current = false;
    api<DesignerProfile>(`/api/designers/${id}`).then(p => setData(p)).catch(() => {});
  }, [pending, scanning, id, setData]);

  if (error && !d) return <Container className="py-24"><ErrorState message={error} onRetry={reload} /></Container>;
  if (!d) return <PageLoading />;

  const go = (k: Tab) => { setTab(k); window.history.replaceState(null, "", k === "works" ? path : `${path}?tab=${k}`); };
  const onKey = (e: React.KeyboardEvent, i: number) => {
    const n = e.key === "ArrowRight" ? i + 1 : e.key === "ArrowLeft" ? i - 1 : e.key === "Home" ? 0 : e.key === "End" ? TABS.length - 1 : null;
    if (n === null) return;
    e.preventDefault();
    const k = TABS[(n + TABS.length) % TABS.length].key;
    go(k); tabs.current[(n + TABS.length) % TABS.length]?.focus();
  };

  const onAdded = (w: PortfolioItem) => {
    setData(p => p && { ...p, portfolio: [w, ...p.portfolio.filter(x => x.id !== w.id)] });
    setFresh(f => ({ ...f, [w.id]: Date.now() + SCAN_MS }));
    setNow(Date.now());
    // The form sits low on the page and the new work lands at the top of the grid: bring it into view.
    setTimeout(() => document.getElementById(`work-${w.id}`)?.scrollIntoView({
      behavior: matchMedia("(prefers-reduced-motion: reduce)").matches ? "auto" : "smooth", block: "center",
    }), 60);
  };
  const onRemoved = (wid: string) => setData(p => p && { ...p, portfolio: p.portfolio.filter(x => x.id !== wid) });
  const onSaved = (p: Pick<DesignerProfile, "fullName" | "specialization" | "city" | "bio">) => {
    setData(x => x && { ...x, ...p });
    if (session) setSession({ ...session, user: { ...session.user, fullName: p.fullName } });
  };

  const verified = d.portfolio.filter(w => w.isVerifiedWork).length;
  const analysed = d.portfolio.filter(w => w.aiStatus === "Done").length;

  return (
    <Container className="py-14">
      <header className="flex items-end justify-between gap-10 border-b rule pb-9">
        <div className="stagger">
          <p className="flex items-center gap-3 text-[15px] text-muted"><span className="font-medium text-ink">{t.title}</span>·<span>{[d.specialization, d.city].filter(Boolean).join(" · ")}</span>{d.isPro && <ProMark />}</p>
          <h1 className="display mt-3 text-[68px] leading-[0.98]">{d.fullName}</h1>
        </div>
        <div className="flex items-end gap-10">
          <dl className="flex gap-8">
            {([[d.portfolio.length, t.stats.works], [verified, t.stats.verified], [analysed, t.stats.analysed]] as const).map(([n, l]) => (
              <div key={l} className="text-right"><dd className="display text-[36px] leading-none tabular-nums">{n}</dd><dt className="mt-1.5 text-[12px] text-muted">{l}</dt></div>
            ))}
          </dl>
          <Link href={`/designers/${d.id}`} className="inline-flex h-11 items-center gap-2 rounded-full border border-line-strong bg-white/60 px-5 text-[14px] font-medium transition-[background-color,color,border-color,transform] duration-200 hover:border-ink hover:bg-ink hover:text-paper active:scale-[0.97]">
            {t.publicProfile}<ArrowUpRight size={16} strokeWidth={1.8} aria-hidden />
          </Link>
        </div>
      </header>

      <div role="tablist" aria-label={t.title} className="mt-8 inline-flex gap-1 rounded-full bg-white/70 p-1 ring-1 ring-black/5">
        {TABS.map(({ key, icon: Icon }, i) => (
          <button key={key} ref={el => { tabs.current[i] = el; }} role="tab" id={`tab-${key}`} aria-selected={tab === key} aria-controls={`panel-${key}`} tabIndex={tab === key ? 0 : -1}
            onClick={() => go(key)} onKeyDown={e => onKey(e, i)}
            className={`inline-flex h-10 items-center gap-2 rounded-full px-5 text-[14px] font-medium transition-[background-color,color,transform] duration-200 active:scale-[0.97] ${tab === key ? "bg-ink text-paper" : "text-ink-soft hover:bg-paper-deep hover:text-ink"}`}>
            <Icon size={16} strokeWidth={1.8} aria-hidden />{t.tabs[key]}
            {key === "works" && pending && <LoaderCircle size={14} className="animate-spin" aria-hidden />}
          </button>
        ))}
      </div>

      <div key={tab} role="tabpanel" id={`panel-${tab}`} aria-labelledby={`tab-${tab}`} className="mt-10 animate-fade">
        {tab === "works" && <WorksPanel works={works} fresh={fresh} now={now} onAdded={onAdded} onRemoved={onRemoved} />}
        {tab === "style" && <StylePanel d={d} />}
        {tab === "profile" && <ProfilePanel d={d} onSaved={onSaved} />}
      </div>
    </Container>
  );
}

export default function StudioPage() {
  const t = usePT().studio;
  const session = useSession();
  return (
    <RoleGate allow={["Designer"]} deniedText={t.denied}>
      {() => session ? <Suspense fallback={<PageLoading />}><Studio id={session.user.id} /></Suspense> : <PageLoading />}
    </RoleGate>
  );
}
