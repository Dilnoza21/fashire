"use client";

import { Suspense, useState } from "react";
import { useParams, useRouter, useSearchParams } from "next/navigation";
import { api, errorMessage, withMinDuration } from "@/lib/api";
import { useSession } from "@/lib/session";
import { useLoad } from "@/lib/use-load";
import type { Contract, DesignerMatch, DesignerProfile, Order, Proposal } from "@/lib/types";
import { shortDate, som } from "@/lib/format";
import { AiThinking, Button, Container, ErrorState, Eyebrow, Notice, PageLoading, ProMark } from "@/components/ui";
import { MatchCard } from "@/components/match-card";
import { TechPackSheet, techPackTitle } from "@/components/tech-pack-sheet";
import { usePT } from "@/lib/i18n";

function Matches({ orderId }: { orderId: string }) {
  const t = usePT().order;
  const { data, error, loading, reload } = useLoad(async () => {
    const matches = await withMinDuration(api<DesignerMatch[]>(`/api/orders/${orderId}/matches`), 2600);
    const profiles = await Promise.all(matches.map(m => api<DesignerProfile>(`/api/designers/${m.designerId}`).catch(() => undefined)));
    return { matches, profiles };
  }, [orderId]);

  return (
    <section className="mt-20">
      <div className="flex items-end justify-between border-b rule pb-6">
        <div>
          <h2 className="display text-[56px]">{t.matches}</h2>
        </div>
        <p className="max-w-md text-right text-[14px] leading-relaxed text-ink-soft">
          {t.matchesNote}
        </p>
      </div>
      <div className="mt-10">
        {loading && <AiThinking steps={t.matchSteps} title={t.matching} />}
        {error && <ErrorState title={t.matchesFailed} message={error} onRetry={reload} />}
        {data && data.matches.length === 0 && <ErrorState title={t.noMatches} message={t.noMatchesBody} />}
        {data && data.matches.length > 0 && (
          <div className="stagger grid grid-cols-3 gap-8">
            {data.matches.map((m, i) => <MatchCard key={m.designerId} m={m} rank={i + 1} profile={data.profiles[i]} />)}
          </div>
        )}
      </div>
    </section>
  );
}

function Proposals({ orderId, open }: { orderId: string; open: boolean }) {
  const router = useRouter();
  const pt = usePT();
  const t = pt.order;
  const [busy, setBusy] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const { data, error: loadError, reload } = useLoad(() => api<Proposal[]>(`/api/orders/${orderId}/proposals`), [orderId]);

  const accept = async (p: Proposal) => {
    setBusy(p.id); setError(null);
    try { const c = await api<Contract>(`/api/proposals/${p.id}/accept`, { method: "POST" }); router.push(`/contracts/${c.id}`); }
    catch (e) { setError(errorMessage(e)); setBusy(null); }
  };

  return (
    <section className="mt-24">
      <div className="flex items-end justify-between border-b rule pb-6">
        <h2 className="display text-[44px]">{t.proposals}</h2>
        <Eyebrow>{data ? t.proposalsCount(data.length) : ""}</Eyebrow>
      </div>
      {loadError && <div className="mt-8"><ErrorState title={t.proposalsFailed} message={loadError} onRetry={reload} /></div>}
      {data?.length === 0 && <p className="py-12 text-[15px] text-muted">{t.noProposals}</p>}
      {error && <div className="mt-6"><Notice>{error}</Notice></div>}
      <div className="stagger divide-y divide-line">
        {data?.map(p => (
          <div key={p.id} className="grid grid-cols-[1.2fr_2fr_auto_auto] items-center gap-10 py-8">
            <div>
              <div className="flex items-center gap-3"><span className="display text-[26px]">{p.designerName}</span>{p.designerIsPro && <ProMark />}</div>
              <div className="eyebrow mt-1.5">{shortDate(p.createdAt)}</div>
            </div>
            <p className="text-[15px] leading-relaxed text-ink-soft">{p.coverLetter}</p>
            <div className="text-right">
              <div className="display text-[28px]">{som(p.proposedPrice)}</div>
              <div className="eyebrow mt-1">{pt.ui.days(p.proposedDays)}</div>
            </div>
            {p.status === "Pending" && open ? (
              <Button onClick={() => accept(p)} busy={busy === p.id} disabled={!!busy}>{t.accept}</Button>
            ) : <span className="eyebrow w-[170px] text-center">{p.status === "Pending" ? "—" : pt.status.proposal[p.status] ?? p.status}</span>}
          </div>
        ))}
      </div>
    </section>
  );
}

function ProposalForm({ order, onDone }: { order: Order; onDone: () => void }) {
  const t = usePT().order;
  const [price, setPrice] = useState(order.budgetAmount);
  const [days, setDays] = useState(order.deadlineDays);
  const [letter, setLetter] = useState(t.letterSample);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const send = async () => {
    setBusy(true); setError(null);
    try { await api(`/api/orders/${order.id}/proposals`, { body: { proposedPrice: price, proposedDays: days, coverLetter: letter } }); onDone(); }
    catch (e) { setError(errorMessage(e)); setBusy(false); }
  };
  const input = "mt-2 w-full rounded-2xl border border-line bg-white/70 px-4 py-2 text-[17px] outline-none focus:border-ink";
  return (
    <section className="mt-20 grid grid-cols-12 gap-12 border-t rule pt-10">
      <div className="col-span-4"><h2 className="display text-[44px]">{t.apply}</h2><p className="mt-3 text-[15px] text-muted">{t.applyNote}</p></div>
      <div className="col-span-8 space-y-7">
        <div className="grid grid-cols-2 gap-8">
          <label><span className="eyebrow">{t.price}</span><input type="number" value={price} onChange={e => setPrice(Number(e.target.value))} className={input} /></label>
          <label><span className="eyebrow">{t.deadline}</span><input type="number" value={days} onChange={e => setDays(Number(e.target.value))} className={input} /></label>
        </div>
        <label className="block"><span className="eyebrow">{t.letter}</span><textarea rows={3} value={letter} onChange={e => setLetter(e.target.value)} className={`${input} resize-none`} /></label>
        {error && <Notice>{error}</Notice>}
        <Button onClick={send} busy={busy}>{t.apply}</Button>
      </div>
    </section>
  );
}

function OrderPage() {
  const { id } = useParams<{ id: string }>();
  const isNew = useSearchParams().get("new") === "1";
  const session = useSession();
  const pt = usePT();
  const t = pt.order;
  const { data: order, error, loading, reload } = useLoad(() => api<Order>(`/api/orders/${id}`), [id, session?.user.id], session !== undefined);

  if (loading && !order) return <PageLoading />;
  if (error || !order) return <Container className="py-24"><ErrorState message={error ?? undefined} onRetry={reload} /></Container>;

  const role = session?.user.role;
  const owner = role === "Admin" || (role === "Client" && session?.user.id === order.clientId);
  const title = order.structuredTz ? techPackTitle({ ...order.structuredTz, title: order.title }) : order.title;

  return (
    <Container className="py-16">
      {isNew && <div className="mb-10 max-w-xl"><Notice tone="ok">{t.placed}</Notice></div>}
      <header className="grid grid-cols-12 gap-12 border-b rule pb-12">
        <div className="col-span-8 stagger">
          <div className="flex gap-2"><span className="rounded-full bg-white/70 px-3 py-1 text-[13px] font-medium ring-1 ring-black/5">{pt.status.order[order.status] ?? order.status}</span>{order.isUrgentTop && <span className="rounded-full bg-accent px-3 py-1 text-[13px] font-medium text-white">{pt.status.urgent}</span>}</div>
          <h1 className="display mt-5 text-[64px]">{title}</h1>
          <p className="mt-6 max-w-2xl text-[17px] leading-relaxed text-ink-soft">{order.rawDescription}</p>
        </div>
        <dl className="col-span-4 self-end divide-y divide-line border-y rule">
          {[[t.budget, som(order.budgetAmount)], [t.term, pt.ui.days(order.deadlineDays)], [t.count, String(order.proposalsCount)], [t.client, order.clientName], [t.posted, shortDate(order.createdAt)]].map(([k, v]) => (
            <div key={k} className="flex justify-between py-3.5"><dt className="eyebrow">{k}</dt><dd className="text-[15px]">{v}</dd></div>
          ))}
        </dl>
      </header>

      {owner && <Matches orderId={order.id} />}
      {owner && <Proposals orderId={order.id} open={order.status === "Open"} />}
      {role === "Designer" && order.status === "Open" && !order.alreadyApplied && <ProposalForm order={order} onDone={reload} />}
      {role === "Designer" && order.alreadyApplied && <div className="mt-16 max-w-xl"><Notice tone="ok">{t.applied}</Notice></div>}

      {order.structuredTz && (
        <section className="mt-24">
          <h2 className="display text-[44px]">{t.brief}</h2>
          <div className="mt-8 max-w-[1100px]"><TechPackSheet tz={{ ...order.structuredTz, title }} reference={`FSH—${order.id.slice(0, 6).toUpperCase()}`} /></div>
        </section>
      )}
    </Container>
  );
}

export default function Page() {
  return <Suspense fallback={<PageLoading />}><OrderPage /></Suspense>;
}
