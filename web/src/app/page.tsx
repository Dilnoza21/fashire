"use client";

import Link from "next/link";
import { useCallback, useEffect, useMemo, useState } from "react";
import { loadCatalog, matchesFilter, type Project, type WorkFilter } from "@/lib/projects";
import type { DesignerCard } from "@/lib/types";
import { useSession } from "@/lib/session";
import { Container, ErrorState, ProMark, VerifiedMark } from "@/components/ui";
import { ProjectCard } from "@/components/project-card";
import { ProjectSheet } from "@/components/project-sheet";
import { SatinWave } from "@/components/satin-wave";
import { EscrowTag, HangTag } from "@/components/hang-tag";

const STEPS = [
  ["Bir gap yozing", "Nima kerakligini oddiy so'zlar bilan yozasiz — AI uni kiyim, o'lcham, partiya va narxga ega dizayn brifiga aylantiradi."],
  ["Isbotlangan moslik", "AI sizga reklamaga emas, aynan shu ish bo'yicha tasdiqlangan portfolioga qarab uchta dizaynerni tanlaydi."],
  ["Pul escrow'da", "To'lov platformada muzlatiladi. Dizayner ishni suv belgisi bilan topshiradi, nusxa avtomatik tekshiriladi."],
  ["Tasdiqlang — tamom", "Siz qabul qilganingizdagina pul o'tadi, ish esa dizaynerning portfoliosiga tasdiqlangan loyiha bo'lib qo'shiladi."],
] as const;

const CATEGORIES: { key: WorkFilter; label: string; note: string; img: string }[] = [
  { key: "lekala", label: "Lekala", note: "Konstruksiya va gradatsiya", img: "/images/cat-lekala.jpg" },
  { key: "eskiz", label: "Eskiz", note: "Kolleksiya chizmalari", img: "/images/cat-eskiz.jpg" },
  { key: "3d", label: "3D namuna", note: "CLO3D, Marvelous Designer", img: "/images/cat-3d.jpg" },
  { key: "tech", label: "Tech pack", note: "Texnologik karta, o'lchamlar", img: "/images/cat-techpack.jpg" },
  { key: "top", label: "Tasdiqlangan", note: "Platformada qabul qilingan ishlar", img: "/images/cat-tayyor.jpg" },
];

function Photo({ src, className = "", alt = "" }: { src: string; className?: string; alt?: string }) {
  return <img src={src} alt={alt} loading="lazy" decoding="async" className={`photo h-full w-full object-cover ${className}`} />;
}

/** Editorial collage: the atelier and the desk, with the escrow hang-tag over them. */
function HeroCollage() {
  return (
    <div className="group relative h-[600px]">
      <SatinWave className="absolute -left-[6%] -right-[22%] top-[16%] h-[76%]" />
      <figure className="absolute right-0 top-0 h-[540px] w-[64%] overflow-hidden rounded-[30px] bg-paper-deep shadow-[0_30px_60px_-34px_rgba(14,14,17,0.55)]">
        <img src="/images/tailor-hat.jpg" alt="Tikuvchi ustaxonada mato bilan ishlamoqda" fetchPriority="high" className="photo h-full w-full object-cover" />
      </figure>
      <figure className="absolute bottom-0 left-[6%] h-[250px] w-[44%] overflow-hidden rounded-[24px] bg-paper-deep ring-[6px] ring-paper shadow-[0_24px_50px_-30px_rgba(14,14,17,0.6)]">
        <Photo src="/images/hands-machine.jpg" alt="Tikuv mashinasida ishlayotgan qo'llar" />
      </figure>
      <figure className="absolute left-[10%] top-[6%] w-[24%] -rotate-3 bg-[#f6f2ea] p-2.5 pb-7 shadow-[0_18px_36px_-22px_rgba(14,14,17,0.5)] transition-transform duration-300 group-hover:rotate-0 motion-reduce:transition-none">
        <img src="/images/plate-dress.jpg" alt="Arxiv moda eskizi: ko'ylak va mato namunasi" className="aspect-[3/4] w-full object-cover" />
        <figcaption className="accent-serif absolute bottom-1.5 left-3 text-[13px] text-ink-soft">eskiz, arxiv</figcaption>
      </figure>
      <HangTag className="absolute right-[48%] top-[-14px] z-10" tilt={-7} thread={84}>
        <EscrowTag amount="4 500 000" note="Dizayner topshiradi, siz tasdiqlaysiz — shundan keyin pul o'tadi." />
      </HangTag>
    </div>
  );
}

function DesignerTag({ d, i }: { d: DesignerCard; i: number }) {
  return (
    <Link href={`/designers/${d.id}`} className="group block rounded-[20px] outline-offset-8" aria-label={`${d.fullName} — portfolio`}>
      <HangTag tilt={i % 2 ? 2.5 : -2.5} thread={46}>
        <div className="w-[280px] px-4 pb-5 pt-10">
          <div className="aspect-[4/5] overflow-hidden rounded-[14px] bg-paper-deep">
            {d.coverImageUrl ? <Photo src={d.coverImageUrl} alt="" /> : <div className="grid h-full place-items-center text-muted">—</div>}
          </div>
          <div className="mt-4 flex items-center gap-2 text-[17px] font-semibold">{d.fullName}{d.isPro && <ProMark />}</div>
          <div className="mt-1 line-clamp-1 text-[13px] text-muted">{d.specialization}</div>
          <div className="mt-3 flex items-center justify-between border-t border-dashed border-line-strong pt-3 text-[12px]">
            <span className="text-ink-soft">{d.city}</span>
            {d.verifiedWorksCount > 0 ? <VerifiedMark label={`${d.verifiedWorksCount} tasdiqlangan`} /> : <span className="text-muted">yangi</span>}
          </div>
        </div>
      </HangTag>
    </Link>
  );
}

export default function Home() {
  const session = useSession();
  const [catalog, setCatalog] = useState<{ designers: DesignerCard[]; projects: Project[] } | null>(null);
  const [failed, setFailed] = useState(false);
  const [open, setOpen] = useState<Project | null>(null);
  const close = useCallback(() => setOpen(null), []);

  const load = useCallback(() => {
    setFailed(false); setCatalog(null);
    loadCatalog().then(setCatalog).catch(() => setFailed(true));
  }, []);
  useEffect(load, [load]);

  const cta = session?.user.role === "Designer" ? "/client" : session ? "/client/new" : "/login?next=/client/new";
  const projects = catalog?.projects ?? [];
  const top = projects.filter(p => p.work.isVerifiedWork).slice(0, 4);
  const rail = top.length >= 4 ? top : projects.slice(0, 4);
  const designers = useMemo(() => [...(catalog?.designers ?? [])]
    .sort((a, b) => b.verifiedWorksCount - a.verifiedWorksCount || b.rating - a.rating).slice(0, 4), [catalog]);
  const facts = catalog && {
    designers: catalog.designers.length,
    cities: new Set(catalog.designers.map(d => d.city)).size,
    verified: projects.filter(p => p.work.isVerifiedWork).length,
  };

  return (
    <>
      <section className="relative overflow-x-clip">
        <Container className="relative grid grid-cols-12 items-center gap-10 pb-8 pt-10">
          <div className="col-span-6 stagger">
            <h1 className="display text-[clamp(48px,4.4vw,88px)] leading-[0.95]">Moda loyihalari —<br /><em>kafolat</em> bilan.</h1>
            <p className="mt-7 max-w-[46ch] text-[17px] leading-relaxed text-ink-soft">
              Fabrikalar va brendlar lekala, eskiz, 3D namuna va tech pack uchun frilans dizaynerlarni topadi. Pul escrow&apos;da turadi, ish suv belgisi bilan topshiriladi.
            </p>
            <div className="mt-8 flex flex-wrap gap-3">
              <Link href={cta} className="inline-flex h-12 items-center rounded-full bg-accent px-7 text-[15px] font-medium text-white shadow-[0_10px_28px_-12px_rgba(38,51,232,0.8)] transition-[background-color,transform] duration-200 hover:bg-accent-deep active:scale-[0.97]">
                Buyurtma berish
              </Link>
              <Link href="/projects" className="sheen inline-flex h-12 items-center rounded-full px-7 text-[15px] font-medium transition-[border-color,transform] duration-200 hover:border-ink active:scale-[0.97]">
                Loyihalarni ko&apos;rish
              </Link>
            </div>
          </div>
          <div className="col-span-6"><HeroCollage /></div>
        </Container>
      </section>

      <section>
        <Container className="pb-24 pt-10">
          <div className="mb-6 flex items-baseline justify-between">
            <h2 className="display text-[40px]">Top loyihalar</h2>
            <Link href="/projects?f=top" className="link-underline text-[15px] font-medium">Barcha loyihalar →</Link>
          </div>
          {failed ? <ErrorState title="Loyihalarni yuklab bo'lmadi" message="Server bilan aloqa yo'q. Backend ishga tushirilganini tekshiring." onRetry={load} />
            : !catalog ? (
              <div className="grid grid-cols-4 gap-6">{[0, 1, 2, 3].map(i => <div key={i} className="aspect-[4/5] animate-pulse rounded-[22px] bg-white/60 ring-1 ring-black/5" />)}</div>
            ) : (
              <div className="stagger grid grid-cols-4 gap-6">
                {rail.map((p, i) => <ProjectCard key={p.work.id} p={p} rank={i + 1} onOpen={setOpen} size="square" glass />)}
              </div>
            )}
        </Container>
      </section>

      <section className="border-y rule bg-white/45">
        <Container className="grid grid-cols-12 items-center gap-12 py-24">
          <figure className="group relative col-span-7 h-[520px]">
            <div className="absolute inset-y-0 left-0 w-[82%] overflow-hidden rounded-[30px] bg-paper-deep"><Photo src="/images/laptop-sketch.jpg" alt="Noutbuk yonida qo'lda chizilayotgan eskiz" /></div>
            <div className="absolute bottom-[-28px] right-0 w-[38%] overflow-hidden rounded-[22px] bg-paper-deep ring-[6px] ring-paper shadow-[0_24px_50px_-30px_rgba(14,14,17,0.6)]">
              <div className="aspect-[4/5]"><Photo src="/images/swatches.jpg" alt="Mato namunalari kitobi" /></div>
            </div>
          </figure>
          <div className="col-span-5">
            <h2 className="display text-[56px] leading-[0.98]">Atelye — <em>har qayerda.</em></h2>
            <p className="mt-6 max-w-[48ch] text-[16px] leading-relaxed text-ink-soft">
              Konstruktor Samarqandda, fabrika Namanganda, buyurtmachi Toshkentda. Fashire ularni bitta ish stoliga yig&apos;adi: dizayn brifi, himoyalangan chat, escrow va topshirish — hammasi bir joyda, kontakt almashmasdan.
            </p>
            {facts && (
              <p className="mt-6 text-[16px] leading-relaxed">
                Hozir platformada <strong className="tabular-nums">{facts.designers}</strong> dizayner, <strong className="tabular-nums">{facts.cities}</strong> shahardan, va <strong className="tabular-nums">{facts.verified}</strong> ta tasdiqlangan ish.
              </p>
            )}
            <ul className="mt-8 space-y-3 text-[15px]">
              {[["Masofadan ishlang", "Studiyangizdan turib buyurtma oling, narx va muddatni o'zingiz belgilaysiz."],
                ["Ishingiz isbot bo'ladi", "Har bir qabul qilingan buyurtma portfolioga tasdiqlangan ish sifatida qo'shiladi."],
                ["Pul kafolatlangan", "Mijoz oldindan to'laydi; siz ishni boshlaganingizda pul allaqachon escrow'da."]].map(([t, d]) => (
                <li key={t} className="flex gap-3">
                  <svg width="18" height="18" viewBox="0 0 18 18" aria-hidden className="mt-0.5 shrink-0 text-accent"><path d="M3.5 9.5l3.5 3.5 7.5-8" fill="none" stroke="currentColor" strokeWidth="1.6" /></svg>
                  <span><strong className="font-semibold">{t}.</strong> <span className="text-ink-soft">{d}</span></span>
                </li>
              ))}
            </ul>
          </div>
        </Container>
      </section>

      <section>
        <Container className="py-24">
          <div className="mb-8 flex items-end justify-between gap-10">
            <h2 className="display max-w-[16ch] text-[56px] leading-[0.98]">Nimani <em>buyurtma</em> qilish mumkin</h2>
            <p className="max-w-[40ch] text-[15px] text-ink-soft">Har bir yo&apos;nalishda — shu ishni avval bajargan, portfoliosida isboti bor dizaynerlar.</p>
          </div>
          <div className="flex h-[480px] gap-3">
            {CATEGORIES.map(c => {
              const n = projects.filter(p => matchesFilter(p, c.key)).length;
              return (
                <Link key={c.key} href={`/projects?f=${c.key}`}
                  className="group relative min-w-0 flex-1 overflow-hidden rounded-[26px] bg-paper-deep outline-offset-4 transition-[flex-grow] duration-300 ease-[cubic-bezier(0.16,1,0.3,1)] hover:flex-[2.2] focus-visible:flex-[2.2] motion-reduce:transition-none">
                  <Photo src={c.img} alt="" className="transition-[filter,transform] duration-300 group-hover:scale-[1.02]" />
                  <div className="absolute inset-x-0 bottom-0 bg-gradient-to-t from-ink/80 via-ink/25 to-transparent p-6 pt-24 text-paper">
                    <div className="flex items-baseline justify-between gap-3">
                      <span className="display truncate text-[28px]">{c.label}</span>
                      {catalog && <span className="text-[13px] tabular-nums text-paper/75">{n}</span>}
                    </div>
                    <p className="mt-1 truncate text-[13px] text-paper/75">{c.note}</p>
                  </div>
                </Link>
              );
            })}
          </div>
        </Container>
      </section>

      {designers.length > 0 && (
        <section className="relative overflow-hidden border-t rule">
          <SatinWave className="absolute inset-x-[-10%] top-[20%] h-[70%] opacity-70" drift={10} />
          <Container className="relative py-24">
            <div className="flex items-end justify-between">
              <h2 className="display text-[56px] leading-[0.98]">Dizaynerlar, <em>yorliq</em> bilan</h2>
              <p className="max-w-[38ch] text-[15px] text-ink-soft">Reyting reklama bilan emas — tasdiqlangan ishlar soni bilan tuziladi.</p>
            </div>
            <div className="mt-6 grid grid-cols-4 justify-items-center gap-6">
              {designers.map((d, i) => <DesignerTag key={d.id} d={d} i={i} />)}
            </div>
          </Container>
        </section>
      )}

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
        <Container className="relative grid grid-cols-12 items-center gap-10 py-24">
          <div className="col-span-7">
            <h2 className="display max-w-[16ch] text-[clamp(44px,4.6vw,80px)] leading-[0.98]">Keyingi kolleksiyangiz <em>shu yerdan</em> boshlanadi.</h2>
            <Link href={cta} className="mt-10 inline-flex h-14 items-center rounded-full bg-ink px-9 text-[16px] font-medium text-paper transition-transform duration-200 active:scale-[0.97]">
              Buyurtma berish
            </Link>
          </div>
          <figure className="group col-span-4 col-start-9 overflow-hidden rounded-[30px] bg-paper-deep shadow-[0_30px_60px_-34px_rgba(14,14,17,0.55)]">
            <div className="aspect-[4/5]"><Photo src="/images/measuring.jpg" alt="Tikuvchi o'lchov lentasi bilan" /></div>
          </figure>
        </Container>
      </section>

      <ProjectSheet project={open} onClose={close} />
    </>
  );
}
