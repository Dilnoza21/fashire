"use client";

import Link from "next/link";
import { api } from "@/lib/api";
import { useRequireAuth } from "@/lib/use-auth";
import { useLoad } from "@/lib/use-load";
import type { Contract, Order, Proposal } from "@/lib/types";
import { shortDate, som } from "@/lib/format";
import { Container, ErrorState, Eyebrow, PageLoading } from "@/components/ui";
import { usePT } from "@/lib/i18n";

function Row({ href, title, meta, right, accent }: { href: string; title: string; meta: string; right: string; accent?: boolean }) {
  return (
    <Link href={href} className="group grid grid-cols-[1fr_auto_auto] items-center gap-10 border-b rule py-6 transition-colors hover:bg-paper-deep">
      <div><div className="display text-[26px] leading-tight group-hover:text-accent">{title}</div><div className="mt-1.5 text-[13px] text-muted">{meta}</div></div>
      <div className={`eyebrow ${accent ? "!text-accent" : ""}`}>{right}</div>
      <span className="pr-2 text-lg transition-transform group-hover:translate-x-1">→</span>
    </Link>
  );
}

function Section({ title, count, children, empty }: { title: string; count?: number; children: React.ReactNode; empty: string }) {
  return (
    <section className="mt-20">
      <div className="flex items-end justify-between border-b rule pb-5"><h2 className="display text-[40px]">{title}</h2><Eyebrow>{count ?? 0}</Eyebrow></div>
      {count ? children : <p className="py-10 text-[15px] text-muted">{empty}</p>}
    </section>
  );
}

export default function Cabinet() {
  const session = useRequireAuth(["Client", "Designer"]);
  const role = session?.user.role;
  const pt = usePT();
  const st = pt.status, cb = pt.cabinet;
  const { data, error, reload } = useLoad(async () => {
    const contracts = await api<Contract[]>("/api/contracts/my");
    if (role === "Client") return { contracts, orders: await api<Order[]>("/api/orders/my"), feed: [] as Order[], proposals: [] as Proposal[] };
    const [feed, proposals] = await Promise.all([api<Order[]>("/api/orders?pageSize=30"), api<Proposal[]>("/api/proposals/my")]);
    return { contracts, orders: [] as Order[], feed, proposals };
  }, [role], !!role);

  if (!session) return <PageLoading />;
  return (
    <Container className="py-16">
      <h1 className="display text-[80px]">{session.user.fullName}</h1>
      <div className="mt-3 flex items-center gap-6">
        <p className="text-[16px] text-muted">{role === "Client" ? cb.client : cb.designer}</p>
        {role === "Designer" && <Link href="/studio" className="link-underline text-[15px] font-medium">{pt.studio.title}: {pt.studio.tabs.works} · {pt.studio.tabs.style} · {pt.studio.tabs.profile} →</Link>}
      </div>
      {error && <div className="mt-12"><ErrorState message={error} onRetry={reload} /></div>}
      {!data && !error && <PageLoading />}
      {data && (
        <div className="grid grid-cols-2 gap-x-16">
          <Section title={cb.contracts} count={data.contracts.length} empty={cb.noContracts}>
            {data.contracts.map(c => (
              <Row key={c.id} href={`/contracts/${c.id}`} title={c.orderTitle} accent={c.status === "Submitted" || c.status === "AwaitingFunding"}
                meta={`${role === "Client" ? c.designerName : c.clientName} · ${som(c.totalAmount)}`} right={st.contract[c.status] ?? c.status} />
            ))}
          </Section>
          {role === "Client" ? (
            <Section title={cb.myOrders} count={data.orders.length} empty={cb.noOrders}>
              {data.orders.map(o => <Row key={o.id} href={`/orders/${o.id}`} title={o.title} meta={`${som(o.budgetAmount)} · ${cb.proposals(o.proposalsCount)} · ${shortDate(o.createdAt)}`} right={st.order[o.status] ?? o.status} accent={o.isUrgentTop} />)}
            </Section>
          ) : (
            <div>
              <Section title={cb.feed} count={data.feed.length} empty={cb.noFeed}>
                {data.feed.map(o => <Row key={o.id} href={`/orders/${o.id}`} title={o.title} meta={`${som(o.budgetAmount)} · ${pt.ui.days(o.deadlineDays)} · ${o.clientName}`}
                  right={o.alreadyApplied ? st.applied : o.isUrgentTop ? st.urgent : st.order.Open} accent={o.isUrgentTop} />)}
              </Section>
              <Section title={cb.myProposals} count={data.proposals.length} empty={cb.noProposals}>
                {data.proposals.map(p => <Row key={p.id} href={`/orders/${p.orderId}`} title={p.orderTitle} meta={`${som(p.proposedPrice)} · ${pt.ui.days(p.proposedDays)}`}
                  right={st.proposal[p.status] ?? p.status} />)}
              </Section>
            </div>
          )}
        </div>
      )}
    </Container>
  );
}
