"use client";

import { Suspense, useEffect, useRef, useState } from "react";
import Link from "next/link";
import { useParams, useSearchParams } from "next/navigation";
import { HubConnection, HubConnectionBuilder, HubConnectionState, LogLevel } from "@microsoft/signalr";
import { api, API_URL, errorMessage } from "@/lib/api";
import { getSession } from "@/lib/session";
import { useRequireAuth } from "@/lib/use-auth";
import type { ChatMessage, Contract, ConversationInfo, SendMessageResult } from "@/lib/types";
import { blockReason, shortDate, time } from "@/lib/format";
import { Container, ErrorState, Eyebrow, PageLoading } from "@/components/ui";

const MAX_VIOLATIONS = 3;

function Thread() {
  const { orderId } = useParams<{ orderId: string }>();
  const peerParam = useSearchParams().get("peer");
  const session = useRequireAuth(["Client", "Designer"]);
  const [info, setInfo] = useState<ConversationInfo | null>(null);
  const [messages, setMessages] = useState<ChatMessage[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [text, setText] = useState("");
  const [sending, setSending] = useState(false);
  const [warning, setWarning] = useState<{ text: string; count: number; mutedUntil: string | null } | null>(null);
  const [live, setLive] = useState(false);
  const hub = useRef<HubConnection | null>(null);
  const end = useRef<HTMLDivElement>(null);
  const me = session?.user.id;

  // Conversation header (peer, order, contract) + history.
  useEffect(() => {
    if (!me) return;
    (async () => {
      try {
        const contracts = await api<Contract[]>("/api/contracts/my");
        const c = contracts.find(x => x.orderId === orderId);
        const peerId = peerParam ?? (c ? (c.clientId === me ? c.designerId : c.clientId) : null);
        if (!peerId) throw new Error("Suhbatdosh topilmadi");
        setInfo({ peerId, peerName: c ? (c.clientId === me ? c.designerName : c.clientName) : "Suhbatdosh", orderTitle: c?.orderTitle ?? "Buyurtma", contract: c ?? null });
        setMessages(await api<ChatMessage[]>(`/api/chat/${orderId}/messages?peerId=${peerId}`));
      } catch (e) { setError(errorMessage(e)); }
    })();
  }, [me, orderId, peerParam]);

  // Real-time: SignalR hub (falls back to REST sending if it cannot connect).
  useEffect(() => {
    if (!me) return;
    const conn = new HubConnectionBuilder()
      .withUrl(`${API_URL}/hubs/chat`, { accessTokenFactory: () => getSession()?.accessToken ?? "" })
      .withAutomaticReconnect().configureLogging(LogLevel.None).build();
    conn.on("ReceiveMessage", (m: ChatMessage) => { if (m.orderId === orderId) setMessages(xs => xs.some(x => x.id === m.id) ? xs : [...xs, m]); });
    conn.onreconnected(() => setLive(true));
    conn.onreconnecting(() => setLive(false));
    conn.start().then(() => setLive(true)).catch(() => setLive(false));
    hub.current = conn;
    return () => { void conn.stop(); };
  }, [me, orderId]);

  useEffect(() => { end.current?.scrollIntoView({ behavior: "smooth", block: "end" }); }, [messages.length]);

  if (!session) return <PageLoading />;
  if (error) return <Container className="py-24"><ErrorState title="Chatni ochib bo'lmadi" message={error} onRetry={() => location.reload()} /></Container>;
  if (!info) return <PageLoading label="Chat ochilmoqda" />;

  const send = async (e: React.FormEvent) => {
    e.preventDefault();
    const content = text.trim();
    if (!content) return;
    setSending(true);
    const req = { orderId, receiverId: info.peerId, content };
    try {
      const r = hub.current?.state === HubConnectionState.Connected
        ? await hub.current.invoke<SendMessageResult>("SendMessage", req)
        : await api<SendMessageResult>("/api/chat/messages", { body: req });
      setMessages(xs => xs.some(x => x.id === r.message.id) ? xs : [...xs, r.message]);
      if (r.message.isBlocked || r.warning) setWarning({ text: r.warning ?? "Xabar yuborilmadi", count: r.violationCount, mutedUntil: r.mutedUntil });
      else { setWarning(null); setText(""); }
      if (r.message.isBlocked) setText("");
    } catch (err) {
      setWarning({ text: errorMessage(err), count: warning?.count ?? 0, mutedUntil: null });
    } finally { setSending(false); }
  };

  const muted = warning?.mutedUntil && new Date(warning.mutedUntil) > new Date();

  return (
    <Container className="py-14">
      <div className="grid h-[calc(100vh-200px)] min-h-[640px] grid-cols-12 border border-ink">
        <aside className="col-span-4 flex flex-col justify-between border-r border-ink bg-paper-deep px-10 py-10">
          <div>
            <Eyebrow>Suhbat</Eyebrow>
            <h1 className="display mt-4 text-[48px] leading-none">{info.peerName}</h1>
            <p className="mt-4 text-[15px] text-ink-soft">{info.orderTitle}</p>
            <div className="mt-6 flex items-center gap-2.5 text-[12px] uppercase tracking-[0.18em] text-muted">
              <span className={`h-1.5 w-1.5 rounded-full ${live ? "bg-ok" : "bg-line-strong"}`} />{live ? "Real vaqtda ulangan" : "Ulanmoqda"}
            </div>
            {info.contract && <Link href={`/contracts/${info.contract.id}`} className="eyebrow link-underline mt-10 inline-block !text-ink">Bitimga qaytish →</Link>}
          </div>
          <div className="border-t border-ink pt-7">
            <Eyebrow className="!text-ink">Anti-Leak himoyasi</Eyebrow>
            <p className="mt-3 text-[14px] leading-relaxed text-ink-soft">
              Telefon raqam, Telegram/Instagram, havola va karta raqamlari avtomatik bloklanadi. Barcha kelishuvlar platforma ichida — shunda to&apos;lov escrow bilan kafolatlanadi.
            </p>
            <div className="mt-5 flex gap-1.5">
              {Array.from({ length: MAX_VIOLATIONS }, (_, i) => <span key={i} className={`h-1 flex-1 ${i < (warning?.count ?? session.user.violationCount) ? "bg-accent" : "bg-line-strong"}`} />)}
            </div>
            <p className="eyebrow mt-2 !text-[10px]">{MAX_VIOLATIONS}-urinishda chat 24 soatga yopiladi</p>
          </div>
        </aside>

        <section className="col-span-8 flex min-h-0 flex-col">
          <div className="flex-1 space-y-5 overflow-y-auto px-12 py-10">
            {messages.length === 0 && <p className="display py-20 text-center text-[26px] italic text-muted">Suhbatni boshlang.</p>}
            {messages.map((m, i) => {
              const mine = m.senderId === me;
              const showDay = i === 0 || shortDate(messages[i - 1].sentAt) !== shortDate(m.sentAt);
              return (
                <div key={m.id}>
                  {showDay && <div className="eyebrow my-6 text-center !text-[10px]">{shortDate(m.sentAt)}</div>}
                  <div className={`flex animate-rise ${mine ? "justify-end" : "justify-start"}`}>
                    <div className="max-w-[62%]">
                      <div className={`px-6 py-4 text-[15px] leading-relaxed ${m.isBlocked ? "border border-dashed border-accent/60 text-muted line-through decoration-accent/50"
                        : mine ? "bg-ink text-paper" : "border rule bg-[#fffdfa]"}`}>{m.content}</div>
                      <div className={`mt-1.5 text-[11px] text-muted ${mine ? "text-right" : ""}`}>
                        {m.isBlocked ? <span className="text-accent">Yuborilmadi · {blockReason(m.blockReason)} bloklandi</span> : time(m.sentAt)}
                      </div>
                    </div>
                  </div>
                </div>
              );
            })}
            <div ref={end} />
          </div>

          {warning && (
            <div key={warning.count + warning.text} className="mx-12 mb-4 flex animate-rise items-start justify-between gap-6 border-l-2 border-accent bg-accent-wash px-7 py-5">
              <div>
                <Eyebrow className="!text-accent">{muted ? "Chat vaqtincha yopildi" : `Ogohlantirish · ${warning.count} / ${MAX_VIOLATIONS}`}</Eyebrow>
                <p className="display mt-2 text-[19px] italic leading-snug">{warning.text}</p>
              </div>
              <button onClick={() => setWarning(null)} className="text-xl leading-none text-muted hover:text-ink" aria-label="Yopish">×</button>
            </div>
          )}

          <form onSubmit={send} className="flex items-center gap-6 border-t border-ink px-12 py-6">
            <input value={text} onChange={e => setText(e.target.value)} disabled={!!muted} placeholder={muted ? "Chat 24 soatga yopilgan" : "Xabar yozing…"}
              className="flex-1 bg-transparent py-3 text-[17px] outline-none placeholder:text-muted disabled:cursor-not-allowed" />
            <button disabled={sending || !text.trim() || !!muted}
              className="h-12 bg-ink px-8 text-[12px] uppercase tracking-[0.2em] text-paper transition-colors hover:bg-accent disabled:opacity-40">Yuborish</button>
          </form>
        </section>
      </div>
    </Container>
  );
}

export default function ChatPage() {
  return <Suspense fallback={<PageLoading />}><Thread /></Suspense>;
}
