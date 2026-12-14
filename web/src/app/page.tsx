"use client";

import Link from "next/link";
import { useCallback, useEffect, useState } from "react";
import { loadProjects, type Project } from "@/lib/projects";
import { useSession } from "@/lib/session";
import { Container, ErrorState } from "@/components/ui";
import { ProjectCard } from "@/components/project-card";
import { ProjectSheet } from "@/components/project-sheet";
import { SatinWave } from "@/components/satin-wave";

const STEPS = [
  ["Bir gap yozing", "Nima kerakligini oddiy so'zlar bilan yozasiz — AI uni kiyim, o'lcham, partiya va narxga ega dizayn brifiga aylantiradi."],
  ["Isbotlangan moslik", "AI sizga reklamaga emas, aynan shu ish bo'yicha tasdiqlangan portfolioga qarab uchta dizaynerni tanlaydi."],
  ["Pul escrow'da", "To'lov platformada muzlatiladi. Dizayner ishni suv belgisi bilan topshiradi, nusxa avtomatik tekshiriladi."],
  ["Tasdiqlang — tamom", "Siz qabul qilganingizdagina pul o'tadi, ish esa dizaynerning portfoliosiga tasdiqlangan loyiha bo'lib qo'shiladi."],
] as const;

function RailSkeleton() {
  return (
    <div className="grid grid-cols-4 gap-6">
      {[0, 1, 2, 3].map(i => <div key={i} className="aspect-[4/5] animate-pulse rounded-[22px] bg-white/50 ring-1 ring-black/5" />)}
    </div>
  );
}

export default function Home() {
  const session = useSession();
  const [projects, setProjects] = useState<Project[] | null>(null);
  const [failed, setFailed] = useState(false);
  const [open, setOpen] = useState<Project | null>(null);
  const close = useCallback(() => setOpen(null), []);

  const load = useCallback(() => {
    setFailed(false); setProjects(null);
    loadProjects().then(setProjects).catch(() => setFailed(true));
  }, []);
  useEffect(load, [load]);

  const cta = session?.user.role === "Designer" ? "/client" : session ? "/client/new" : "/login?next=/client/new";
  const top = (projects ?? []).filter(p => p.work.isVerifiedWork).slice(0, 4);
  const rail = top.length >= 4 ? top : (projects ?? []).slice(0, 4);

  return (
    <>
      <section className="relative overflow-hidden">
        <SatinWave className="absolute left-[-8%] right-[-8%] top-[30%] h-[80%]" />
        <Container className="relative pb-20 pt-10">
          <div className="grid grid-cols-12 items-end gap-10">
            <h1 className="display col-span-8 text-[clamp(52px,5.4vw,112px)] leading-[0.95]">
              Moda loyihalari —<br /><em>kafolat</em> bilan.
            </h1>
            <div className="col-span-4 pb-3">
              <p className="max-w-[44ch] text-[16px] leading-relaxed text-ink-soft">
                Pul escrow&apos;da turadi, ish suv belgisi bilan topshiriladi va faqat siz tasdiqlaganda to&apos;lanadi. Pastda — platformada tasdiqlangan eng sara loyihalar.
              </p>
              <div className="mt-7 flex flex-wrap gap-3">
                <Link href={cta} className="inline-flex h-12 items-center rounded-full bg-accent px-7 text-[15px] font-medium text-white shadow-[0_10px_28px_-12px_rgba(38,51,232,0.8)] transition-[background-color,transform] duration-200 hover:bg-accent-deep active:scale-[0.97]">
                  Buyurtma berish
                </Link>
                <Link href="/projects" className="sheen inline-flex h-12 items-center rounded-full px-7 text-[15px] font-medium transition-[border-color,transform] duration-200 hover:border-ink active:scale-[0.97]">
                  Loyihalarni ko&apos;rish
                </Link>
              </div>
            </div>
          </div>

          <div className="mt-8">
            <div className="mb-5 flex items-baseline justify-between">
              <h2 className="text-[20px] font-semibold">Top loyihalar</h2>
              <Link href="/projects?f=top" className="link-underline text-[15px] font-medium">Barcha loyihalar →</Link>
            </div>
            {failed ? <ErrorState title="Loyihalarni yuklab bo'lmadi" message="Server bilan aloqa yo'q. Backend ishga tushirilganini tekshiring." onRetry={load} />
              : !projects ? <RailSkeleton />
              : (
                <div className="stagger grid grid-cols-4 gap-6">
                  {rail.map((p, i) => <ProjectCard key={p.work.id} p={p} rank={i + 1} onOpen={setOpen} size="square" glass />)}
                </div>
              )}
          </div>
        </Container>
      </section>

      <section className="border-t rule bg-white/40">
        <Container className="py-24">
          <h2 className="display max-w-[18ch] text-[52px]">Buyurtmadan <em>tasdiqlangan</em> loyihagacha</h2>
          <ol className="relative mt-16 grid grid-cols-4 gap-10">
            <svg aria-hidden className="absolute -top-6 left-0 h-6 w-full text-line-strong" preserveAspectRatio="none" viewBox="0 0 400 24">
              <path d="M0 12 C 50 0, 50 24, 100 12 S 150 0, 200 12 S 250 24, 300 12 S 350 0, 400 12" fill="none" stroke="currentColor" strokeWidth="1" vectorEffect="non-scaling-stroke" />
            </svg>
            {STEPS.map(([t, d], i) => (
              <li key={t}>
                <span className="text-[13px] font-semibold tabular-nums text-accent">{i + 1}</span>
                <h3 className="mt-3 text-[22px] font-semibold">{t}</h3>
                <p className="mt-3 text-[15px] leading-relaxed text-ink-soft">{d}</p>
              </li>
            ))}
          </ol>
        </Container>
      </section>

      <section className="relative overflow-hidden">
        <SatinWave className="absolute right-[-15%] top-[-25%] h-[150%] w-[80%] opacity-80" drift={10} />
        <Container className="relative flex items-end justify-between gap-10 py-28">
          <h2 className="display max-w-[16ch] text-[clamp(44px,4.6vw,80px)] leading-[0.98]">Keyingi kolleksiyangiz <em>shu yerdan</em> boshlanadi.</h2>
          <Link href={cta} className="mb-3 inline-flex h-14 shrink-0 items-center rounded-full bg-ink px-9 text-[16px] font-medium text-paper transition-transform duration-200 active:scale-[0.97]">
            Buyurtma berish
          </Link>
        </Container>
      </section>

      <ProjectSheet project={open} onClose={close} />
    </>
  );
}
