"use client";

import Link from "next/link";
import { useEffect, useRef, useState } from "react";
import { ArrowRight, ArrowUpRight, Check, Search, Sparkles } from "lucide-react";
import { api } from "@/lib/api";
import { useLang } from "@/lib/i18n";
import type { DesignerCard } from "@/lib/types";
import { ProMark } from "./ui";

/**
 * Demo of AI matching from a one-line search: the query is read as a brief (garment, sizes, work needed),
 * then the best-matching designers are ranked with a score and a reason. Scenarios mirror the backend's
 * keyword-mode results for the seeded showcase designers; names link to their real profiles.
 */
type L = "uz" | "ru" | "en";
type Tr = Record<L, string>;
interface Pick { name: string; score: number; reason: Tr }
interface Scenario { keys: RegExp; brief: Tr[]; picks: Pick[] }

const tr = (uz: string, ru: string, en: string): Tr => ({ uz, ru, en });

const SCENARIOS: Scenario[] = [
  {
    keys: /palto|paltos|coat|пальто|kurtka|куртк|trench|тренч|ustki/i,
    brief: [tr("Ayollar paltosi · 50 dona", "Женское пальто · 50 шт.", "Women's coat · 50 pcs"), tr("Oversize", "Oversize", "Oversize"), tr("42–52", "42–52", "42–52"),
      tr("Lekala", "Лекала", "Pattern"), tr("Gradatsiya", "Градация", "Grading"), tr("Texnologik karta", "Тех. карта", "Spec sheet")],
    picks: [
      { name: "Nodira Yusupova", score: 92, reason: tr("3 ta palto ishi, 2 tasi tasdiqlangan · lekala, gradatsiya · 4.9/5", "3 работы с пальто, 2 подтверждены · лекала, градация · 4.9/5", "3 coat works, 2 verified · pattern, grading · 4.9/5") },
      { name: "Shahlo Ergasheva", score: 51, reason: tr("Bolalar kiyimi · lekala bor, palto yo'q", "Детская одежда · есть лекала, нет пальто", "Kidswear · has patterns, no coats") },
      { name: "Bekzod Nazarov", score: 50, reason: tr("Sport kiyimi · lekala bor, ustki kiyim yo'q", "Спортивная одежда · лекала есть, верхней одежды нет", "Sportswear · patterns, no outerwear") },
    ],
  },
  {
    keys: /maktab|bolalar|school|kid|child|школ|детск/i,
    brief: [tr("Maktab formasi · 200 dona", "Школьная форма · 200 шт.", "School uniform · 200 pcs"), tr("6–14 yosh", "6–14 лет", "Ages 6–14"),
      tr("Eskiz", "Эскиз", "Sketch"), tr("Lekala", "Лекала", "Pattern"), tr("Tech pack", "Тех. пакет", "Tech pack")],
    picks: [
      { name: "Shahlo Ergasheva", score: 94, reason: tr("Maktab formasi kolleksiyalari · tech pack · 4.7/5", "Коллекции школьной формы · тех. пакет · 4.7/5", "School uniform collections · tech pack · 4.7/5") },
      { name: "Nodira Yusupova", score: 48, reason: tr("Lekala va gradatsiya kuchli, bolalar kiyimi yo'q", "Сильные лекала и градация, детской одежды нет", "Strong patterns and grading, no kidswear") },
      { name: "Bekzod Nazarov", score: 41, reason: tr("Trikotaj forma tajribasi", "Опыт трикотажной формы", "Knit uniform experience") },
    ],
  },
  {
    keys: /sport|futbol|football|xudi|hood|trikotaj|knit|спорт|футбол|худи|трикотаж|leggings/i,
    brief: [tr("Sport forma · 120 dona", "Спортивная форма · 120 шт.", "Sports kit · 120 pcs"), tr("Sublimatsiya printi", "Сублимационная печать", "Sublimation print"),
      tr("Print", "Принт", "Print"), tr("Lekala", "Лекала", "Pattern"), tr("Tech pack", "Тех. пакет", "Tech pack")],
    picks: [
      { name: "Bekzod Nazarov", score: 93, reason: tr("Futbol klubi formasi, xudi, leggings · print", "Форма футбольного клуба, худи, леггинсы · принт", "Football kit, hoodies, leggings · print") },
      { name: "Timur Abdullayev", score: 55, reason: tr("3D namuna (CLO3D) · sport yo'q", "3D-образец (CLO3D) · без спорта", "3D sample (CLO3D) · no sportswear") },
      { name: "Shahlo Ergasheva", score: 44, reason: tr("Forma tajribasi, trikotaj kam", "Опыт формы, мало трикотажа", "Uniform experience, little knitwear") },
    ],
  },
  {
    keys: /kelin|ko'ylak|koylak|dress|wedding|bridal|плать|свадеб|kechki|evening|вечерн/i,
    brief: [tr("Kelinlik ko'ylagi · 1 dona", "Свадебное платье · 1 шт.", "Wedding dress · 1 pc"), tr("Korset", "Корсет", "Corset"),
      tr("Eskiz", "Эскиз", "Sketch"), tr("Lekala", "Лекала", "Pattern"), tr("Namuna tikish", "Пошив образца", "Sample sewing")],
    picks: [
      { name: "Gulnora Saidova", score: 95, reason: tr("Kelinlik va kechki ko'ylaklar · PRO · tasdiqlangan ishlar", "Свадебные и вечерние платья · PRO · подтверждённые работы", "Bridal and evening dresses · PRO · verified works") },
      { name: "Timur Abdullayev", score: 60, reason: tr("3D ko'ylak namunalari", "3D-образцы платьев", "3D dress samples") },
      { name: "Dilfuza Karimova", score: 52, reason: tr("Zardo'zi bezak · ko'ylak kam", "Вышивка zardo'zi · мало платьев", "Zardozi embroidery · few dresses") },
    ],
  },
  {
    keys: /atlas|adras|milliy|chopon|zardo|national|ikat|атлас|адрас|национ|чапан/i,
    brief: [tr("Atlas chopon · kapsula", "Атласный чапан · капсула", "Atlas chapan · capsule"), tr("Milliy uslub", "Национальный стиль", "National style"),
      tr("Eskiz", "Эскиз", "Sketch"), tr("Lekala", "Лекала", "Pattern")],
    picks: [
      { name: "Dilfuza Karimova", score: 96, reason: tr("Atlas, adras, zardo'zi · milliy kolleksiyalar", "Атлас, адрас, zardo'zi · национальные коллекции", "Atlas, adras, zardozi · national collections") },
      { name: "Gulnora Saidova", score: 54, reason: tr("Kechki ko'ylak, milliy elementlar", "Вечерние платья, национальные элементы", "Evening wear, national accents") },
      { name: "Nodira Yusupova", score: 40, reason: tr("Ustki kiyim lekalasi", "Лекала верхней одежды", "Outerwear patterns") },
    ],
  },
  {
    keys: /3d|clo|marvelous|3д|render|рендер/i,
    brief: [tr("3D namuna · 4 model", "3D-образец · 4 модели", "3D sample · 4 styles"), tr("CLO3D", "CLO3D", "CLO3D"), tr("3D model", "3D-модель", "3D model"), tr("Tech pack", "Тех. пакет", "Tech pack")],
    picks: [
      { name: "Timur Abdullayev", score: 95, reason: tr("CLO3D va Marvelous Designer · PRO", "CLO3D и Marvelous Designer · PRO", "CLO3D and Marvelous Designer · PRO") },
      { name: "Nodira Yusupova", score: 57, reason: tr("CLO3D tekshiruvli palto namunasi", "Образец пальто с проверкой в CLO3D", "Coat sample checked in CLO3D") },
      { name: "Gulnora Saidova", score: 46, reason: tr("Ko'ylak namunalari", "Образцы платьев", "Dress samples") },
    ],
  },
];

const COPY = {
  uz: { h: "Kimni qidiryapsiz?", em: "AI topadi.", lead: "Kerakli ishni oddiy so'zlar bilan yozing — AI uni brifga aylantiradi va dizaynerlarni haqiqiy portfoliosi bo'yicha saralaydi.",
    ph: "Masalan: ayollar paltosi, 50 dona, lekala", go: "Qidirish", try: "Sinab ko'ring:", chips: ["Ayollar paltosi", "Maktab formasi", "Sport forma", "Kelinlik ko'ylagi", "Atlas chopon"],
    steps: ["So'rov o'qilmoqda", "Tech pack tuzilmoqda", "Portfoliolar solishtirilmoqda"], brief: "AI Tech Pack", designer: "Dizayner", score: "Ball", reason: "Sabab",
    none: "Aniq mos topilmadi. Kiyim turini yozing, masalan:", profile: "Profil", order: "Shu brif bilan buyurtma berish" },
  ru: { h: "Кого вы ищете?", em: "AI найдёт.", lead: "Опишите задачу своими словами — AI превратит её в бриф и отранжирует дизайнеров по реальному портфолио.",
    ph: "Например: женское пальто, 50 шт., лекала", go: "Найти", try: "Попробуйте:", chips: ["Женское пальто", "Школьная форма", "Спортивная форма", "Свадебное платье", "Атласный чапан"],
    steps: ["Читаем запрос", "Составляем тех. пакет", "Сравниваем портфолио"], brief: "AI Tech Pack", designer: "Дизайнер", score: "Балл", reason: "Причина",
    none: "Точного совпадения нет. Укажите изделие, например:", profile: "Профиль", order: "Заказать с этим брифом" },
  en: { h: "Who are you looking for?", em: "AI finds them.", lead: "Describe the job in plain words — AI turns it into a brief and ranks designers by their real portfolios.",
    ph: "For example: women's coat, 50 pcs, pattern", go: "Search", try: "Try:", chips: ["Women's coat", "School uniform", "Sports kit", "Wedding dress", "Atlas chapan"],
    steps: ["Reading the request", "Drafting the tech pack", "Comparing portfolios"], brief: "AI Tech Pack", designer: "Designer", score: "Score", reason: "Reason",
    none: "No clear match. Name a garment, for example:", profile: "Profile", order: "Order with this brief" },
};

const initials = (n: string) => n.split(/\s+/).map(w => w[0]).slice(0, 2).join("");

function Row({ p, i, d, lang, profile }: { p: Pick; i: number; d?: DesignerCard; lang: L; profile: string }) {
  const [w, setW] = useState(0);
  useEffect(() => { const t = setTimeout(() => setW(p.score), 120 + i * 140); return () => clearTimeout(t); }, [p.score, i]);
  const lead = i === 0;
  return (
    <li className="grid animate-rise grid-cols-[44px_1fr_170px_1.2fr_auto] items-center gap-5 border-t rule py-4 first:border-t-0" style={{ animationDelay: `${i * 110}ms` }}>
      {d?.coverImageUrl
        ? <img src={d.coverImageUrl} alt="" className="h-11 w-11 rounded-full object-cover ring-1 ring-black/5" />
        : <span className="grid h-11 w-11 place-items-center rounded-full bg-ink text-[13px] font-semibold text-paper">{initials(p.name)}</span>}
      <div className="min-w-0">
        <div className="flex items-center gap-2"><span className={`truncate text-[17px] font-semibold ${lead ? "text-ink" : "text-ink-soft"}`}>{p.name}</span>{d?.isPro && <ProMark />}</div>
        {d && <div className="truncate text-[13px] text-muted">{d.specialization}</div>}
      </div>
      <div className="flex items-center gap-3">
        <div className="h-1.5 flex-1 overflow-hidden rounded-full bg-paper-deep"><div className={`h-full rounded-full transition-[width] duration-700 ease-out ${lead ? "bg-accent" : "bg-ink/50"}`} style={{ width: `${w}%` }} /></div>
        <span className={`display w-9 text-right text-[24px] tabular-nums leading-none ${lead ? "text-accent" : ""}`}>{p.score}</span>
      </div>
      <p className="text-[14px] leading-snug text-ink-soft">{p.reason[lang]}</p>
      {d ? <Link href={`/designers/${d.id}`} className="inline-flex h-9 items-center gap-1.5 rounded-full border border-line-strong px-3.5 text-[13px] font-medium transition-[background-color,color,border-color] duration-200 hover:border-ink hover:bg-ink hover:text-paper">{profile}<ArrowUpRight size={14} aria-hidden /></Link> : <span />}
    </li>
  );
}

export function AiSearch() {
  const { lang } = useLang();
  const c = COPY[lang];
  const [q, setQ] = useState("");
  const [phase, setPhase] = useState<"idle" | "thinking" | "done">("idle");
  const [step, setStep] = useState(0);
  const [hit, setHit] = useState<Scenario | null>(null);
  const [designers, setDesigners] = useState<DesignerCard[]>([]);
  const timers = useRef<ReturnType<typeof setTimeout>[]>([]);

  useEffect(() => { api<DesignerCard[]>("/api/designers?pageSize=50", { token: null }).then(setDesigners).catch(() => {}); }, []);
  useEffect(() => () => timers.current.forEach(clearTimeout), []);

  const run = (text: string) => {
    timers.current.forEach(clearTimeout);
    const t = text.trim();
    if (t.length < 3) { setPhase("idle"); return; }
    setPhase("thinking"); setStep(0);
    timers.current = [
      setTimeout(() => setStep(1), 450),
      setTimeout(() => setStep(2), 900),
      setTimeout(() => { setHit(SCENARIOS.find(s => s.keys.test(t)) ?? null); setPhase("done"); }, 1400),
    ];
  };

  // Typing searches on its own after a short pause; Enter or a chip searches at once.
  const typed = useRef(false);
  useEffect(() => {
    if (!typed.current) return;
    const t = setTimeout(() => run(q), 650);
    return () => clearTimeout(t);
  }, [q]);

  const pickChip = (s: string) => { typed.current = false; setQ(s); run(s); };
  const byName = (n: string) => designers.find(d => d.fullName === n);

  return (
    <section className="border-b rule bg-white/40">
      <div className="mx-auto max-w-[1680px] px-10 py-20">
        <div className="grid grid-cols-12 items-end gap-12">
          <h2 className="display col-span-6 text-[56px] leading-[0.98]">{c.h} <em>{c.em}</em></h2>
          <p className="col-span-5 col-start-8 text-[16px] leading-relaxed text-ink-soft">{c.lead}</p>
        </div>

        <form role="search" onSubmit={e => { e.preventDefault(); typed.current = false; run(q); }}
          className="mt-10 flex items-center gap-3 rounded-full border border-line bg-white/80 py-2 pl-6 pr-2 shadow-[0_20px_50px_-36px_rgba(14,14,17,0.5)] transition-colors focus-within:border-ink">
          <Search size={22} strokeWidth={1.6} className="shrink-0 text-muted" aria-hidden />
          <input value={q} onChange={e => { typed.current = true; setQ(e.target.value); }} placeholder={c.ph} aria-label={c.ph}
            className="h-12 flex-1 bg-transparent text-[20px] outline-none placeholder:text-muted" />
          <button className="inline-flex h-12 items-center gap-2 rounded-full bg-accent px-7 text-[15px] font-medium text-white transition-[background-color,transform] duration-200 hover:bg-accent-deep active:scale-[0.97]">
            <Sparkles size={17} strokeWidth={1.8} aria-hidden />{c.go}
          </button>
        </form>
        <div className="mt-4 flex flex-wrap items-center gap-2 text-[14px]">
          <span className="mr-1 text-muted">{c.try}</span>
          {c.chips.map(s => (
            <button key={s} type="button" onClick={() => pickChip(s)}
              className="rounded-full border border-line-strong bg-white/60 px-3.5 py-1.5 transition-[background-color,color,border-color] duration-200 hover:border-ink hover:bg-ink hover:text-paper">{s}</button>
          ))}
        </div>

        <div aria-live="polite" className="mt-10">
          {phase === "thinking" && (
            <div className="flex animate-fade items-center gap-6 rounded-[24px] bg-white/70 px-7 py-6 ring-1 ring-black/5">
              <Sparkles size={20} className="ai-pulse shrink-0 text-accent" aria-hidden />
              {c.steps.map((s, i) => (
                <span key={s} className={`inline-flex items-center gap-1.5 text-[15px] transition-colors duration-300 ${i < step ? "text-ink" : i === step ? "font-medium text-accent" : "text-muted"}`}>{i < step && <Check size={15} strokeWidth={2.2} className="text-ok" aria-hidden />}{s}</span>
              ))}
            </div>
          )}
          {phase === "done" && hit && (
            <div className="grid animate-fade grid-cols-12 gap-6">
              <div className="col-span-4 rounded-[24px] bg-ink px-7 py-6 text-paper">
                <div className="flex items-center gap-2 text-[13px] text-paper/60"><Sparkles size={14} aria-hidden />{c.brief}</div>
                <div className="stagger mt-4 flex flex-wrap gap-2">
                  {hit.brief.map((b, i) => <span key={i} className={`rounded-full px-3.5 py-1.5 text-[14px] ${i === 0 ? "bg-paper font-medium text-ink" : "bg-paper/10 text-paper"}`}>{b[lang]}</span>)}
                </div>
                <Link href="/client/new" className="mt-8 inline-flex items-center gap-2 text-[14px] font-medium text-paper underline-offset-4 hover:underline">{c.order}<ArrowRight size={15} aria-hidden /></Link>
              </div>
              <div className="col-span-8 rounded-[24px] bg-white/80 px-7 py-3 ring-1 ring-black/5">
                <div className="grid grid-cols-[44px_1fr_170px_1.2fr_auto] gap-5 pb-1 pt-3 text-[12px] text-muted"><span /><span>{c.designer}</span><span>{c.score}</span><span>{c.reason}</span><span /></div>
                <ol>{hit.picks.map((p, i) => <Row key={p.name + lang} p={p} i={i} d={byName(p.name)} lang={lang} profile={c.profile} />)}</ol>
              </div>
            </div>
          )}
          {phase === "done" && !hit && (
            <p className="animate-fade text-[15px] text-ink-soft">{c.none} {c.chips.slice(0, 3).join(", ")}.</p>
          )}
        </div>
      </div>
    </section>
  );
}
