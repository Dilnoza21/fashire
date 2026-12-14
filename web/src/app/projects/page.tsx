"use client";

import { Suspense, useCallback, useDeferredValue, useEffect, useLayoutEffect, useMemo, useRef, useState } from "react";
import { useSearchParams } from "next/navigation";
import { loadProjects, matchesFilter, WORK_FILTERS, type Project, type WorkFilter } from "@/lib/projects";
import { Container, ErrorState } from "@/components/ui";
import { ProjectCard } from "@/components/project-card";
import { ProjectSheet } from "@/components/project-sheet";
import { SatinWave } from "@/components/satin-wave";

/** Segmented control whose ink pill slides to the chosen tab (250 ms); arrow keys move between tabs. */
function Segmented({ value, onChange, counts }: { value: WorkFilter; onChange: (v: WorkFilter) => void; counts: Record<WorkFilter, number> }) {
  const refs = useRef<Partial<Record<WorkFilter, HTMLButtonElement | null>>>({});
  const [pill, setPill] = useState<{ x: number; w: number } | null>(null);
  useLayoutEffect(() => {
    const el = refs.current[value];
    if (el) setPill({ x: el.offsetLeft, w: el.offsetWidth });
  }, [value, counts]);
  const keys = WORK_FILTERS.map(f => f.key);
  const onKey = (e: React.KeyboardEvent) => {
    const d = e.key === "ArrowRight" ? 1 : e.key === "ArrowLeft" ? -1 : 0;
    if (!d) return;
    e.preventDefault();
    const next = keys[(keys.indexOf(value) + d + keys.length) % keys.length];
    onChange(next); refs.current[next]?.focus();
  };
  return (
    <div role="tablist" aria-label="Loyiha turi" onKeyDown={onKey} className="sheen relative inline-flex rounded-full p-1">
      {pill && <span aria-hidden className="absolute inset-y-1 rounded-full bg-ink transition-[transform,width] duration-[250ms] ease-[cubic-bezier(0.16,1,0.3,1)]"
        style={{ transform: `translateX(${pill.x - 4}px)`, width: pill.w, left: 4 }} />}
      {WORK_FILTERS.map(f => (
        <button key={f.key} ref={el => { refs.current[f.key] = el; }} role="tab" aria-selected={value === f.key} tabIndex={value === f.key ? 0 : -1}
          onClick={() => onChange(f.key)}
          className={`relative z-10 rounded-full px-4 py-2 text-[14px] font-medium transition-colors duration-200 ${value === f.key ? "text-paper" : "text-ink-soft hover:text-ink"}`}>
          {f.label} <span className={`ml-1 tabular-nums ${value === f.key ? "text-paper/60" : "text-muted"}`}>{counts[f.key]}</span>
        </button>
      ))}
    </div>
  );
}

function ProjectsGallery() {
  const params = useSearchParams();
  const initial = (WORK_FILTERS.some(f => f.key === params.get("f")) ? params.get("f") : "all") as WorkFilter;
  const [filter, setFilter] = useState<WorkFilter>(initial);
  const [query, setQuery] = useState("");
  const q = useDeferredValue(query.trim().toLowerCase());
  const [projects, setProjects] = useState<Project[] | null>(null);
  const [failed, setFailed] = useState(false);
  const [open, setOpen] = useState<Project | null>(null);
  const close = useCallback(() => setOpen(null), []);

  const load = useCallback(() => { setFailed(false); setProjects(null); loadProjects().then(setProjects).catch(() => setFailed(true)); }, []);
  useEffect(load, [load]);

  const choose = (f: WorkFilter) => {
    setFilter(f);
    const url = new URL(location.href);
    if (f === "all") url.searchParams.delete("f"); else url.searchParams.set("f", f);
    history.replaceState(null, "", url);
  };

  const searched = useMemo(() => (projects ?? []).filter(p => !q ||
    [p.work.title, p.work.description, p.designer.fullName, ...p.work.aiTags, p.work.style?.garmentType ?? ""].join(" ").toLowerCase().includes(q)), [projects, q]);
  const counts = useMemo(() => Object.fromEntries(WORK_FILTERS.map(f => [f.key, searched.filter(p => matchesFilter(p, f.key)).length])) as Record<WorkFilter, number>, [searched]);
  const visible = searched.filter(p => matchesFilter(p, filter));

  return (
    <>
      <section className="relative overflow-hidden border-b rule">
        <SatinWave className="absolute right-[-12%] top-[-30%] h-[170%] w-[70%]" drift={10} />
        <Container className="relative pb-12 pt-16">
          <h1 className="display text-[clamp(56px,6vw,104px)] leading-[0.95]">Loyihalar</h1>
          <p className="mt-5 max-w-[52ch] text-[16px] leading-relaxed text-ink-soft">
            Platformadagi dizaynerlarning ishlari. Tasdiqlangan loyihalar — Fashire orqali bajarilib, buyurtmachi qabul qilgan ishlar; ular har doim birinchi turadi.
          </p>
        </Container>
      </section>

      <div className="glass sticky top-[72px] z-30 border-b border-white/60 bg-paper/75 backdrop-blur-xl">
        <Container className="flex items-center justify-between gap-6 py-4">
          <Segmented value={filter} onChange={choose} counts={counts} />
          <label className="sheen flex h-11 w-[320px] items-center gap-3 rounded-full px-4 focus-within:border-ink">
            <svg width="16" height="16" viewBox="0 0 16 16" aria-hidden className="text-muted"><circle cx="7" cy="7" r="5.25" fill="none" stroke="currentColor" strokeWidth="1.5" /><path d="M11 11l3.5 3.5" stroke="currentColor" strokeWidth="1.5" /></svg>
            <input value={query} onChange={e => setQuery(e.target.value)} placeholder="Qidirish: palto, lekala, dizayner…" aria-label="Loyihalarni qidirish"
              className="w-full bg-transparent text-[15px] outline-none placeholder:text-muted" />
            {query && <button onClick={() => setQuery("")} aria-label="Tozalash" className="text-muted hover:text-ink">
              <svg width="12" height="12" viewBox="0 0 14 14" aria-hidden><path d="M1 1l12 12M13 1L1 13" stroke="currentColor" strokeWidth="1.6" /></svg></button>}
          </label>
        </Container>
      </div>

      <Container className="py-12">
        {failed && <ErrorState title="Loyihalarni yuklab bo'lmadi" message="Server bilan aloqa yo'q. Backend ishga tushirilganini tekshiring." onRetry={load} />}
        {!failed && !projects && (
          <div className="grid grid-cols-4 gap-x-6 gap-y-12 2xl:grid-cols-5">{Array.from({ length: 8 }, (_, i) => <div key={i} className="aspect-[3/4] animate-pulse rounded-[22px] bg-white/60 ring-1 ring-black/5" />)}</div>
        )}
        {projects && visible.length === 0 && (
          <div className="animate-fade py-24 text-center">
            <p className="display text-[32px]">Hech narsa topilmadi</p>
            <p className="mt-3 text-[15px] text-muted">Boshqa so&apos;z bilan qidiring yoki filtrni almashtiring.</p>
            <button onClick={() => { setQuery(""); choose("all"); }} className="sheen mt-8 h-11 rounded-full px-6 text-[14px] font-medium hover:border-ink">Barcha loyihalar</button>
          </div>
        )}
        {projects && visible.length > 0 && (
          <div key={filter + q} className="stagger grid grid-cols-4 gap-x-6 gap-y-12 2xl:grid-cols-5">
            {visible.map(p => <ProjectCard key={p.work.id} p={p} onOpen={setOpen} />)}
          </div>
        )}
      </Container>
      <ProjectSheet project={open} onClose={close} />
    </>
  );
}

export default function ProjectsPage() {
  return <Suspense><ProjectsGallery /></Suspense>;
}
