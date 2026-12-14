"use client";

import Link from "next/link";
import { Suspense, useEffect, useRef, useState } from "react";
import { useSearchParams } from "next/navigation";
import { ArrowLeft, BadgeCheck, CreditCard, Info, Lock, MessagesSquare, Rocket, RotateCcw, ShieldCheck, Smartphone, Sparkles, Star, Wallet, Zap } from "lucide-react";
import type { LucideIcon } from "lucide-react";
import { money, useLang, useT } from "@/lib/i18n";
import { commissionPct, DEALS, MOCK_BALANCE, SERVICES } from "@/lib/mock";
import { RoleGate } from "@/components/role-gate";

type Item = "escrow" | "top" | "pro" | "boost";
type Method = "card" | "payme" | "click" | "balance";
type Phase = "form" | "processing" | "done";

const ITEM_ICON: Record<Item, LucideIcon> = { escrow: ShieldCheck, top: Zap, pro: Star, boost: Rocket };
const METHOD_ICON: Record<Method, LucideIcon> = { card: CreditCard, payme: Smartphone, click: Smartphone, balance: Wallet };
/** A brand pays for deals and order promotion; a designer pays only for PRO and profile Boost. */
const ITEMS = { Client: ["escrow", "top"], Designer: ["pro", "boost"] } as const satisfies Record<string, readonly Item[]>;
type PayRole = keyof typeof ITEMS;
const METHOD_FEE: Record<Method, number> = { card: 0.01, payme: 0, click: 0, balance: 0 };

const fmtCard = (v: string) => v.replace(/\D/g, "").slice(0, 16).replace(/(\d{4})(?=\d)/g, "$1 ");
const fmtExp = (v: string) => v.replace(/\D/g, "").slice(0, 4).replace(/^(\d{2})(\d)/, "$1/$2");

function Option({ selected, onSelect, icon: Icon, title, note, right, name, value }: {
  selected: boolean; onSelect: () => void; icon: LucideIcon; title: string; note: string; right?: React.ReactNode; name: string; value: string;
}) {
  return (
    <label className={`flex cursor-pointer items-center gap-4 rounded-[20px] border p-4 transition-[background-color,border-color,box-shadow,transform] duration-200 active:scale-[0.99] has-[:focus-visible]:ring-2 has-[:focus-visible]:ring-accent
      ${selected ? "border-ink bg-white shadow-[0_14px_30px_-22px_rgba(14,14,17,0.6)]" : "border-line bg-white/60 hover:border-line-strong hover:bg-white"}`}>
      <input type="radio" name={name} value={value} checked={selected} onChange={onSelect} className="sr-only" />
      <span className={`grid h-11 w-11 shrink-0 place-items-center rounded-full transition-colors duration-200 ${selected ? "bg-ink text-paper" : "bg-paper-deep text-ink-soft"}`}>
        <Icon size={19} strokeWidth={1.75} aria-hidden />
      </span>
      <span className="min-w-0 flex-1">
        <span className="block text-[15px] font-semibold">{title}</span>
        <span className="block truncate text-[13px] text-muted">{note}</span>
      </span>
      {right}
      <span aria-hidden className={`grid h-5 w-5 shrink-0 place-items-center rounded-full border-2 transition-colors duration-200 ${selected ? "border-accent" : "border-line-strong"}`}>
        <span className={`h-2.5 w-2.5 rounded-full bg-accent transition-transform duration-200 ${selected ? "scale-100" : "scale-0"}`} />
      </span>
    </label>
  );
}

function Checkout({ role }: { role: PayRole }) {
  const t = useT();
  const { lang } = useLang();
  const params = useSearchParams();
  const initialDeal = DEALS.find(d => d.id === params.get("deal") && d.status === "awaiting") ?? DEALS.find(d => d.status === "awaiting")!;
  const items: readonly Item[] = ITEMS[role];
  const asked = params.get("item") as Item | null;
  const [item, setItem] = useState<Item>(asked && items.includes(asked) ? asked : items[0]);
  const [dealId, setDealId] = useState(initialDeal.id);
  const [method, setMethod] = useState<Method>("card");
  const [card, setCard] = useState("8600 1234 5678 9012");
  const [exp, setExp] = useState("09/28");
  const [error, setError] = useState<string | null>(null);
  const [phase, setPhase] = useState<Phase>("form");
  const [step, setStep] = useState(0);
  const [receipt, setReceipt] = useState<{ id: string; at: Date } | null>(null);
  const timers = useRef<ReturnType<typeof setTimeout>[]>([]);
  useEffect(() => () => timers.current.forEach(clearTimeout), []);

  const deal = DEALS.find(d => d.id === dealId)!;
  const amount = item === "escrow" ? deal.amount : SERVICES[item];
  const fee = Math.round(amount * METHOD_FEE[method]);
  const total = amount + fee;
  const pct = commissionPct(deal);
  const short = method === "balance" && total > MOCK_BALANCE;
  const awaiting = DEALS.filter(d => d.status === "awaiting");

  const pay = () => {
    setError(null);
    const digits = card.replace(/\D/g, "");
    if (method === "card" && digits.length !== 16) { setError(t.payment.invalidCard); return; }
    if (short) return;
    setPhase("processing"); setStep(0);
    timers.current.push(
      setTimeout(() => setStep(1), 700),
      setTimeout(() => setStep(2), 1400),
      setTimeout(() => {
        if (method === "card" && digits.endsWith("0000")) { setPhase("form"); setError(t.payment.declined); return; }
        setReceipt({ id: `TX-${Date.now().toString(36).toUpperCase().slice(-8)}`, at: new Date() });
        setPhase("done");
      }, 2100),
    );
  };
  const reset = () => { setPhase("form"); setReceipt(null); setError(null); };

  const methodName = t.payment.methods[method][0];

  if (phase === "done" && receipt) {
    return (
      <div className="mx-auto max-w-[560px] px-6 pt-16">
        <div className="pop-in relative overflow-hidden rounded-[30px] border border-white/80 bg-white/85 p-10 text-center shadow-[0_40px_80px_-50px_rgba(14,14,17,0.6)]">
          <div aria-hidden className="satin absolute -right-1/4 -top-1/3 h-72 w-[120%] opacity-40" />
          <svg viewBox="0 0 52 52" className="relative mx-auto h-16 w-16" aria-hidden>
            <circle cx="26" cy="26" r="25" fill="#2633e8" />
            <path className="draw" d="M15 27 l7 7 l15 -16" fill="none" stroke="white" strokeWidth="4" strokeLinecap="round" strokeLinejoin="round" />
          </svg>
          <h1 role="status" className="display relative mt-6 text-[36px]">{t.payment.successTitle}</h1>
          <p className="relative mx-auto mt-3 max-w-[40ch] text-[15px] text-ink-soft">{item === "escrow" ? t.payment.successEscrow : t.payment.successOther}</p>
          <dl className="relative mt-8 divide-y divide-dashed divide-line-strong rounded-[20px] bg-paper-deep/70 px-5 text-left text-[14px]">
            {[
              [t.payment.items[item][0], item === "escrow" ? deal.project[lang] : t.payment.items[item][1]],
              [t.payment.total, money(total, lang)],
              [t.payment.via, methodName],
              [t.payment.tx, receipt.id],
              [t.payment.date, receipt.at.toLocaleString(lang === "en" ? "en-GB" : lang === "ru" ? "ru-RU" : "uz-UZ")],
            ].map(([k, v]) => (
              <div key={k} className="flex justify-between gap-6 py-3"><dt className="shrink-0 whitespace-nowrap text-muted">{k}</dt><dd className="text-right font-medium tabular-nums">{v}</dd></div>
            ))}
          </dl>
          <div className="relative mt-8 flex justify-center gap-3">
            <button onClick={reset} className="sheen inline-flex h-12 items-center gap-2 rounded-full px-6 text-[15px] font-medium transition-transform active:scale-[0.97]">
              <RotateCcw size={17} aria-hidden />{t.payment.again}
            </button>
            <Link href={`/messages?c=${"c" + deal.id.slice(1)}`} className="inline-flex h-12 items-center gap-2 rounded-full bg-ink px-6 text-[15px] font-medium text-paper transition-transform active:scale-[0.97]">
              <MessagesSquare size={17} aria-hidden />{t.payment.toMessages}
            </Link>
          </div>
        </div>
      </div>
    );
  }

  const busy = phase === "processing";
  return (
    <div className="mx-auto grid max-w-[1280px] grid-cols-12 gap-10 px-10 pt-10">
      <div className="col-span-7">
        <Link href="/messages" className="inline-flex h-10 items-center gap-2 rounded-full pr-4 text-[14px] text-ink-soft transition-colors hover:text-ink">
          <ArrowLeft size={17} aria-hidden />{t.nav.messages}
        </Link>
        <h1 className="display mt-4 text-[56px]">{role === "Designer" ? t.payment.titlePro : t.payment.title}</h1>
        <p className="mt-3 max-w-[52ch] text-[16px] leading-relaxed text-ink-soft">{role === "Designer" ? t.payment.leadPro : t.payment.lead}</p>

        <fieldset className="mt-10" disabled={busy}>
          <legend className="mb-4 text-[18px] font-semibold">{t.payment.what}</legend>
          <div className="grid grid-cols-2 gap-3">
            {items.map(k => (
              <Option key={k} name="item" value={k} selected={item === k} onSelect={() => setItem(k)} icon={ITEM_ICON[k]}
                title={t.payment.items[k][0]} note={t.payment.items[k][1]} />
            ))}
          </div>
          {item === "escrow" && (
            <div className="msg-in mt-4">
              <label htmlFor="deal" className="mb-2 block text-[13px] text-muted">{t.payment.deal}</label>
              <select id="deal" value={dealId} onChange={e => setDealId(e.target.value)}
                className="h-12 w-full rounded-[16px] border border-line bg-white px-4 text-[15px] outline-none focus:ring-2 focus:ring-accent">
                {awaiting.map(d => <option key={d.id} value={d.id}>{d.project[lang]} · {d.designer} · {money(d.amount, lang)}</option>)}
              </select>
            </div>
          )}
        </fieldset>

        <fieldset className="mt-10" disabled={busy}>
          <legend className="mb-4 text-[18px] font-semibold">{t.payment.method}</legend>
          <div className="space-y-3">
            {(["card", "payme", "click", "balance"] as Method[]).map(k => (
              <Option key={k} name="method" value={k} selected={method === k} onSelect={() => { setMethod(k); setError(null); }} icon={METHOD_ICON[k]}
                title={t.payment.methods[k][0]} note={t.payment.methods[k][1]}
                right={k === "balance" ? <span className={`text-[13px] tabular-nums ${total > MOCK_BALANCE ? "text-red-700" : "text-ink-soft"}`}>{money(MOCK_BALANCE, lang)}</span> : undefined} />
            ))}
          </div>
          {method === "card" && (
            <div className="msg-in mt-4 grid grid-cols-[1fr_140px] gap-3 rounded-[20px] bg-white/70 p-4">
              <label className="block">
                <span className="mb-1.5 block text-[13px] text-muted">{t.payment.cardNumber}</span>
                <input inputMode="numeric" autoComplete="cc-number" value={card} onChange={e => { setCard(fmtCard(e.target.value)); setError(null); }}
                  aria-invalid={!!error} className="h-12 w-full rounded-[14px] border border-line bg-white px-4 text-[16px] tabular-nums tracking-wide outline-none focus:ring-2 focus:ring-accent" />
              </label>
              <label className="block">
                <span className="mb-1.5 block text-[13px] text-muted">{t.payment.expiry}</span>
                <input inputMode="numeric" autoComplete="cc-exp" value={exp} onChange={e => setExp(fmtExp(e.target.value))} placeholder="MM/YY"
                  className="h-12 w-full rounded-[14px] border border-line bg-white px-4 text-[16px] tabular-nums outline-none focus:ring-2 focus:ring-accent" />
              </label>
            </div>
          )}
          {(method === "payme" || method === "click") && (
            <p className="msg-in mt-4 flex gap-2.5 rounded-[18px] bg-white/70 p-4 text-[14px] text-ink-soft"><Smartphone size={17} className="mt-0.5 shrink-0" aria-hidden />{t.payment.appNote(methodName)}</p>
          )}
          {short && <p role="alert" className="msg-in mt-4 rounded-[18px] bg-red-50 p-4 text-[14px] text-red-800">{t.payment.insufficient}</p>}
        </fieldset>
      </div>

      <aside className="col-span-5">
        <div className="sticky top-[96px] overflow-hidden rounded-[28px] border border-white/80 bg-white/85 shadow-[0_40px_80px_-50px_rgba(14,14,17,0.6)]">
          {item === "escrow" && <div className="h-40 bg-paper-deep"><img key={deal.image} src={deal.image} alt="" className="photo msg-in h-full w-full object-cover" /></div>}
          <div className="p-7">
            <h2 className="text-[18px] font-semibold">{t.payment.summary}</h2>
            <div className="mt-1 flex items-center gap-2 text-[14px] text-ink-soft">
              {item === "escrow" ? <>{deal.project[lang]} · {deal.designer}{deal.pro && <BadgeCheck size={15} className="text-accent" aria-label="PRO" />}</> : <><Sparkles size={15} aria-hidden />{t.payment.items[item][0]}</>}
            </div>
            <dl className="mt-6 space-y-3 text-[15px]">
              <div className="flex justify-between"><dt className="text-ink-soft">{t.payment.amount}</dt><dd className="tabular-nums">{money(amount, lang)}</dd></div>
              <div className="flex justify-between"><dt className="text-ink-soft">{t.payment.fee}</dt><dd className="tabular-nums">{fee ? money(fee, lang) : money(0, lang)}</dd></div>
              <div className="flex items-baseline justify-between border-t border-dashed border-line-strong pt-4">
                <dt className="font-semibold">{t.payment.total}</dt>
                <dd key={total} className="display msg-in text-[30px] tabular-nums">{money(total, lang)}</dd>
              </div>
              {item === "escrow" && (
                <div className="flex justify-between gap-4 rounded-[14px] bg-paper-deep/70 px-3 py-2.5 text-[13px]">
                  <dt className="text-muted">{t.payment.designerGets(pct)}</dt><dd className="shrink-0 tabular-nums">{money(amount * (1 - pct / 100), lang)}</dd>
                </div>
              )}
            </dl>
            {error && <p role="alert" className="msg-in mt-5 rounded-[14px] bg-red-50 px-4 py-3 text-[14px] text-red-800">{error}</p>}
            <button onClick={pay} disabled={busy || short} aria-busy={busy}
              className={`mt-6 inline-flex h-14 w-full items-center justify-center gap-2.5 rounded-full text-[16px] font-medium text-white transition-[background-color,transform,opacity] duration-200 active:scale-[0.98] disabled:opacity-50 ${busy ? "cursor-wait bg-ink" : "bg-accent shadow-[0_12px_30px_-12px_rgba(38,51,232,0.8)] hover:bg-accent-deep"}`}>
              {busy ? <><span className="h-4 w-4 animate-spin rounded-full border-2 border-white border-t-transparent" /><span aria-live="polite">{t.payment.processing[step]}…</span></>
                : <><Lock size={17} aria-hidden />{t.payment.pay(money(total, lang))}</>}
            </button>
            {busy && (
              <div className="mt-4 flex gap-1.5" aria-hidden>
                {t.payment.processing.map((_, i) => <span key={i} className={`h-1 flex-1 rounded-full transition-colors duration-300 ${i <= step ? "bg-accent" : "bg-paper-deep"}`} />)}
              </div>
            )}
            <p className="mt-5 flex items-center gap-2 text-[12px] text-muted"><ShieldCheck size={14} aria-hidden />{t.payment.secure}</p>
            <p className="mt-2 flex items-center gap-2 text-[12px] text-muted"><Info size={14} aria-hidden />{t.payment.sandbox}</p>
          </div>
        </div>
      </aside>
    </div>
  );
}

export default function PaymentPage() {
  const t = useT();
  return (
    <RoleGate allow={["Client", "Designer"] as const} deniedText={t.common.onlyPayment}>
      {role => <Suspense><Checkout role={role} /></Suspense>}
    </RoleGate>
  );
}
