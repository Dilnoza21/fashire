"use client";

import Link from "next/link";
import { Suspense, useEffect, useMemo, useRef, useState } from "react";
import { useSearchParams } from "next/navigation";
import { AlertTriangle, Check, CheckCheck, CreditCard, FileText, Info, Paperclip, Search, SendHorizontal, ShieldCheck, X } from "lucide-react";
import { clock, money, useLang, useT, type Lang } from "@/lib/i18n";
import { AUTO_REPLIES, leaks, type MockConversation, type MockMessage } from "@/lib/mock";
import { updateConversations, useConversations, type ChatRole } from "@/lib/mock-store";
import { RoleGate } from "@/components/role-gate";

const text = (m: MockMessage, lang: Lang) => (typeof m.text === "string" ? m.text : m.text[lang]);
const last = (c: MockConversation) => c.messages[c.messages.length - 1];

function Avatar({ c, size = 44, inverted }: { c: MockConversation; size?: number; inverted?: boolean }) {
  return (
    <span className="relative shrink-0" style={{ width: size, height: size }}>
      <span className={`grid h-full w-full place-items-center rounded-full text-[14px] font-semibold ${inverted ? "bg-white/15 text-paper" : "sheen"}`}>{c.with.initials}</span>
      {c.online && <span className={`absolute bottom-0 right-0 h-3 w-3 rounded-full bg-emerald-500 ring-2 ${inverted ? "ring-ink" : "ring-white"}`} />}
    </span>
  );
}

function StatusIcon({ m, seen }: { m: MockMessage; seen: boolean }) {
  const t = useT();
  if (m.from !== "me") return null;
  return seen
    ? <CheckCheck size={15} strokeWidth={2} className="text-accent" aria-label={t.messages.seen} />
    : <Check size={15} strokeWidth={2} className="text-muted" aria-label={t.messages.sent} />;
}

function Inbox({ role }: { role: ChatRole }) {
  const t = useT();
  const { lang } = useLang();
  const all = useConversations(role);
  const params = useSearchParams();
  const [activeId, setActiveId] = useState(params.get("c") ?? "c1");
  const [query, setQuery] = useState("");
  const [draft, setDraft] = useState("");
  const [warning, setWarning] = useState(false);
  const [typing, setTyping] = useState<string | null>(null);
  const [seenUpTo, setSeenUpTo] = useState<Record<string, string>>({});
  const scroller = useRef<HTMLDivElement>(null);
  const input = useRef<HTMLTextAreaElement>(null);
  const timers = useRef<ReturnType<typeof setTimeout>[]>([]);
  const activeIdRef = useRef(activeId);
  useEffect(() => { activeIdRef.current = activeId; }, [activeId]);
  useEffect(() => () => timers.current.forEach(clearTimeout), []);

  const list = useMemo(() => {
    const q = query.trim().toLowerCase();
    return (all ?? [])
      .filter(c => !q || c.with.name.toLowerCase().includes(q) || c.deal.project[lang].toLowerCase().includes(q))
      .sort((a, b) => last(b).at - last(a).at);
  }, [all, query, lang]);
  const active = all?.find(c => c.id === activeId) ?? null;

  // Opening a conversation reads it.
  useEffect(() => {
    if (active?.unread) updateConversations(role, cs => cs.map(c => (c.id === active.id ? { ...c, unread: 0 } : c)));
  }, [role, active?.id, active?.unread]);
  useEffect(() => { setWarning(false); setDraft(""); }, [activeId]);
  useEffect(() => {
    const el = scroller.current;
    if (el) el.scrollTo({ top: el.scrollHeight, behavior: matchMedia("(prefers-reduced-motion: reduce)").matches ? "auto" : "smooth" });
  }, [active?.messages.length, typing, activeId]);

  const send = () => {
    const body = draft.trim();
    if (!body || !active) return;
    if (leaks(body)) { setWarning(true); return; }
    setWarning(false); setDraft("");
    const id = `u${Date.now()}`;
    const cid = active.id;
    updateConversations(role, cs => cs.map(c => (c.id === cid ? { ...c, messages: [...c.messages, { id, from: "me", text: body, at: Date.now() }] } : c)));
    // Demo counterpart: reads after a moment, types, answers.
    timers.current.push(
      setTimeout(() => setSeenUpTo(s => ({ ...s, [cid]: id })), 900),
      setTimeout(() => setTyping(cid), 1400),
      setTimeout(() => {
        setTyping(null);
        const reply = AUTO_REPLIES[Math.floor(Math.random() * AUTO_REPLIES.length)];
        updateConversations(role, cs => cs.map(c => (c.id === cid
          ? { ...c, messages: [...c.messages, { id: `r${Date.now()}`, from: "them", text: reply, at: Date.now() }], unread: c.id === activeIdRef.current ? 0 : c.unread + 1 }
          : c)));
      }, 3200),
    );
    input.current?.focus();
  };
  const isSeen = (c: MockConversation, m: MockMessage) => {
    if (m.from !== "me") return false;
    const idx = c.messages.findIndex(x => x.id === m.id);
    const theirLater = c.messages.slice(idx + 1).some(x => x.from === "them");
    const marker = seenUpTo[c.id];
    const markerIdx = marker ? c.messages.findIndex(x => x.id === marker) : -1;
    return theirLater || idx <= markerIdx;
  };

  if (!all) return <div className="h-[calc(100vh-72px)]" />;

  return (
    <div className="mx-auto grid h-[calc(100vh-72px-32px)] min-h-[620px] max-w-[1680px] grid-cols-[360px_1fr_320px] gap-4 px-10 pt-6">
      {/* Conversation list */}
      <aside aria-label={t.messages.conversations} className="flex min-h-0 flex-col overflow-hidden rounded-[26px] border border-white/80 bg-white/70 shadow-[0_24px_60px_-40px_rgba(14,14,17,0.5)] backdrop-blur-xl">
        <div className="p-5 pb-3">
          <h1 className="display text-[32px]">{t.messages.title}</h1>
          <label className="mt-4 flex h-11 items-center gap-2.5 rounded-full bg-paper-deep px-4 text-muted focus-within:ring-2 focus-within:ring-accent">
            <Search size={16} aria-hidden />
            <input value={query} onChange={e => setQuery(e.target.value)} placeholder={t.messages.search} aria-label={t.messages.search}
              className="w-full bg-transparent text-[14px] text-ink outline-none placeholder:text-muted" />
          </label>
        </div>
        <ul className="min-h-0 flex-1 space-y-1 overflow-y-auto px-2.5 pb-3">
          {list.length === 0 && <li className="px-4 py-10 text-center text-[14px] text-muted">{t.messages.empty}</li>}
          {list.map(c => {
            const m = last(c);
            const on = c.id === activeId;
            return (
              <li key={c.id}>
                <button onClick={() => setActiveId(c.id)} aria-current={on ? "true" : undefined}
                  className={`flex w-full items-center gap-3 rounded-[18px] p-3 text-left transition-[background-color,transform] duration-200 active:scale-[0.98] ${on ? "bg-ink text-paper" : "hover:bg-paper-deep"}`}>
                  <Avatar c={c} inverted={on} />
                  <span className="min-w-0 flex-1">
                    <span className="flex items-baseline justify-between gap-2">
                      <span className="truncate text-[15px] font-semibold">{c.with.name}</span>
                      <span className={`shrink-0 text-[12px] tabular-nums ${on ? "text-paper/60" : "text-muted"}`}>{clock(new Date(m.at), lang)}</span>
                    </span>
                    <span className={`block truncate text-[12px] ${on ? "text-paper/60" : "text-muted"}`}>{c.deal.project[lang]}</span>
                    <span className="mt-0.5 flex items-center gap-2">
                      <span className={`min-w-0 flex-1 truncate text-[13px] ${on ? "text-paper/85" : c.unread ? "font-medium text-ink" : "text-ink-soft"}`}>
                        {typing === c.id ? <em className="not-italic text-accent">{t.messages.typing}</em> : text(m, lang)}
                      </span>
                      {c.unread > 0 && !on && <span className="grid h-5 min-w-5 place-items-center rounded-full bg-accent px-1.5 text-[11px] font-semibold text-white">{c.unread}</span>}
                    </span>
                  </span>
                </button>
              </li>
            );
          })}
        </ul>
      </aside>

      {/* Thread */}
      <section className="flex min-h-0 flex-col overflow-hidden rounded-[26px] border border-white/80 bg-white/80 shadow-[0_24px_60px_-40px_rgba(14,14,17,0.5)]">
        {!active ? <div className="grid flex-1 place-items-center text-muted">{t.messages.noSelection}</div> : (
          <>
            <header className="flex items-center gap-3 border-b rule px-6 py-4">
              <Avatar c={active} size={40} />
              <div className="min-w-0 flex-1">
                <div className="truncate text-[16px] font-semibold">{active.with.name}</div>
                <div className={`text-[12px] ${typing === active.id ? "text-accent" : "text-muted"}`}>
                  {typing === active.id ? t.messages.typing : active.online ? t.messages.online : t.messages.lastSeen(clock(new Date(Date.now() - active.lastSeenMin * 60_000), lang))}
                </div>
              </div>
              <span className="inline-flex items-center gap-1.5 rounded-full bg-emerald-50 px-3 py-1.5 text-[12px] font-medium text-emerald-800">
                <ShieldCheck size={14} aria-hidden />Anti-Leak
              </span>
            </header>
            <div ref={scroller} className="min-h-0 flex-1 space-y-3 overflow-y-auto px-6 py-6" aria-live="polite">
              <div className="mx-auto w-fit rounded-full bg-paper-deep px-3 py-1 text-[12px] text-muted">{t.messages.today}</div>
              {active.messages.map(m => {
                const mine = m.from === "me";
                return (
                  <div key={m.id} className={`msg-in flex ${mine ? "justify-end" : "justify-start"}`}>
                    <div className={`max-w-[62%] rounded-[20px] px-4 py-2.5 text-[15px] leading-relaxed ${mine ? "rounded-br-[6px] bg-ink text-paper" : "rounded-bl-[6px] bg-paper-deep text-ink"}`}>
                      {m.attachment && (
                        <div className={`mb-2 overflow-hidden rounded-[14px] ${mine ? "bg-white/10" : "bg-white"}`}>
                          <img src={m.attachment.image} alt="" className="photo h-40 w-full object-cover" />
                          <div className="flex items-center gap-2 px-3 py-2 text-[13px]"><FileText size={15} aria-hidden />{m.attachment.name}</div>
                        </div>
                      )}
                      <p className="whitespace-pre-wrap">{text(m, lang)}</p>
                      <div className={`mt-1 flex items-center justify-end gap-1 text-[11px] tabular-nums ${mine ? "text-paper/60" : "text-muted"}`}>
                        {clock(new Date(m.at), lang)}<StatusIcon m={m} seen={isSeen(active, m)} />
                      </div>
                    </div>
                  </div>
                );
              })}
              {typing === active.id && (
                <div className="msg-in flex justify-start" aria-label={t.messages.typing}>
                  <div className="flex gap-1 rounded-[20px] rounded-bl-[6px] bg-paper-deep px-4 py-3.5">
                    {[0, 1, 2].map(i => <span key={i} className="typing-dot h-2 w-2 rounded-full bg-muted" style={{ animationDelay: `${i * 160}ms` }} />)}
                  </div>
                </div>
              )}
            </div>
            <div className="border-t rule p-4">
              {warning && (
                <div role="alert" className="msg-in mb-3 flex items-start gap-3 rounded-[16px] bg-red-50 px-4 py-3 text-[14px] text-red-800">
                  <AlertTriangle size={18} className="mt-0.5 shrink-0" aria-hidden />
                  <span className="flex-1">{t.messages.blocked}</span>
                  <button onClick={() => setWarning(false)} aria-label={t.common.close} className="grid h-7 w-7 place-items-center rounded-full hover:bg-red-100"><X size={15} aria-hidden /></button>
                </div>
              )}
              <form onSubmit={e => { e.preventDefault(); send(); }} className="flex items-end gap-2">
                <button type="button" aria-label={t.messages.attach} title={t.messages.attach}
                  className="grid h-12 w-12 shrink-0 place-items-center rounded-full text-ink-soft transition-[background-color,transform] hover:bg-paper-deep active:scale-[0.94]">
                  <Paperclip size={19} strokeWidth={1.75} aria-hidden />
                </button>
                <textarea ref={input} rows={1} value={draft} placeholder={t.messages.placeholder} aria-label={t.messages.placeholder}
                  onChange={e => { setDraft(e.target.value); if (warning) setWarning(false); }}
                  onKeyDown={e => { if (e.key === "Enter" && !e.shiftKey && !e.nativeEvent.isComposing) { e.preventDefault(); send(); } }}
                  className={`max-h-36 min-h-12 flex-1 resize-none rounded-[24px] bg-paper-deep px-5 py-3 text-[15px] outline-none transition-shadow focus:ring-2 ${warning ? "ring-2 ring-red-400" : "focus:ring-accent"}`} />
                <button type="submit" disabled={!draft.trim()} aria-label={t.messages.send}
                  className="inline-flex h-12 shrink-0 items-center gap-2 rounded-full bg-accent px-5 text-[15px] font-medium text-white transition-[background-color,transform,opacity] duration-200 hover:bg-accent-deep active:scale-[0.96] disabled:opacity-40">
                  <SendHorizontal size={18} strokeWidth={2} aria-hidden />{t.messages.send}
                </button>
              </form>
              <p className="mt-2 px-14 text-[12px] text-muted">{t.messages.hint}</p>
            </div>
          </>
        )}
      </section>

      {/* Deal panel */}
      {active && (
        <aside className="flex min-h-0 flex-col gap-4 overflow-y-auto">
          <div className="overflow-hidden rounded-[26px] border border-white/80 bg-white/80">
            <div className="aspect-[4/3] bg-paper-deep"><img key={active.deal.image} src={active.deal.image} alt="" className="photo msg-in h-full w-full object-cover" /></div>
            <div className="p-5">
              <div className="text-[12px] text-muted">{t.messages.deal}</div>
              <div className="mt-1 text-[17px] font-semibold leading-snug">{active.deal.project[lang]}</div>
              <div className="mt-4 flex items-baseline justify-between">
                <span className="display text-[26px] tabular-nums">{money(active.deal.amount, lang)}</span>
              </div>
              <div className="mt-3 flex items-center gap-2 text-[13px]">
                <span className={`h-2 w-2 rounded-full ${active.deal.status === "awaiting" ? "bg-amber-500" : "bg-emerald-500"}`} />
                <span className="text-muted">{t.messages.escrow}:</span>
                <span className="font-medium">{t.messages.status[active.deal.status]}</span>
              </div>
              {active.deal.status === "awaiting" && role === "Designer" && (
                <p className="mt-5 rounded-[14px] bg-amber-50 px-4 py-3 text-[13px] text-amber-900">{t.messages.waitClient}</p>
              )}
              {active.deal.status === "awaiting" && role === "Client" && (
                <Link href={`/payment?deal=${active.deal.id}`}
                  className="mt-5 flex h-12 items-center justify-center gap-2 rounded-full bg-ink text-[15px] font-medium text-paper transition-[background-color,transform] duration-200 hover:bg-[#26262c] active:scale-[0.97]">
                  <CreditCard size={18} strokeWidth={1.75} aria-hidden />{t.messages.pay}
                </Link>
              )}
            </div>
          </div>
          <p className="flex gap-2.5 rounded-[18px] bg-white/60 p-4 text-[13px] leading-relaxed text-ink-soft">
            <Info size={16} className="mt-0.5 shrink-0" aria-hidden />{t.messages.demo}
          </p>
        </aside>
      )}
    </div>
  );
}

export default function MessagesPage() {
  const t = useT();
  return (
    <RoleGate allow={["Client", "Designer"] as const} deniedText={t.common.onlyMessages}>
      {role => <Suspense><Inbox role={role} /></Suspense>}
    </RoleGate>
  );
}
