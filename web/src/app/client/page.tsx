"use client";

import Link from "next/link";
import { api } from "@/lib/api";
import { useRequireAuth } from "@/lib/use-auth";
import { useLoad } from "@/lib/use-load";
import type { Contract, Order, Proposal } from "@/lib/types";
import { shortDate, som } from "@/lib/format";
import { Container, ErrorState, Eyebrow, PageLoading } from "@/components/ui";

const CONTRACT_STATUS: Record<string, string> = {
  AwaitingFunding: "To'lov kutilmoqda", Funded: "Escrow'da", Submitted: "Ish topshirildi", Approved: "Yakunlangan", Disputed: "Nizo", Refunded: "Qaytarilgan",
};
const ORDER_STATUS: Record<string, string> = { Open: "Ochiq", InProgress: "Bajarilmoqda", Completed: "Yakunlangan", Cancelled: "Bekor qilingan" };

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
      <p className="mt-3 text-[16px] text-muted">{role === "Client" ? "Buyurtmachi kabineti" : "Dizayner kabineti"}</p>
      {error && <div className="mt-12"><ErrorState message={error} onRetry={reload} /></div>}
      {!data && !error && <PageLoading />}
      {data && (
        <div className="grid grid-cols-2 gap-x-16">
          <Section title="Bitimlar" count={data.contracts.length} empty="Hali bitim yo'q.">
            {data.contracts.map(c => (
              <Row key={c.id} href={`/contracts/${c.id}`} title={c.orderTitle} accent={c.status === "Submitted" || c.status === "AwaitingFunding"}
                meta={`${role === "Client" ? c.designerName : c.clientName} · ${som(c.totalAmount)}`} right={CONTRACT_STATUS[c.status] ?? c.status} />
            ))}
          </Section>
          {role === "Client" ? (
            <Section title="Buyurtmalarim" count={data.orders.length} empty="Hali buyurtma yo'q.">
              {data.orders.map(o => <Row key={o.id} href={`/orders/${o.id}`} title={o.title} meta={`${som(o.budgetAmount)} · ${o.proposalsCount} ariza · ${shortDate(o.createdAt)}`} right={ORDER_STATUS[o.status] ?? o.status} accent={o.isUrgentTop} />)}
            </Section>
          ) : (
            <div>
              <Section title="Buyurtmalar lentasi" count={data.feed.length} empty="Ochiq buyurtma yo'q.">
                {data.feed.map(o => <Row key={o.id} href={`/orders/${o.id}`} title={o.title} meta={`${som(o.budgetAmount)} · ${o.deadlineDays} kun · ${o.clientName}`}
                  right={o.alreadyApplied ? "Ariza yuborilgan" : o.isUrgentTop ? "Shoshilinch" : "Ochiq"} accent={o.isUrgentTop} />)}
              </Section>
              <Section title="Arizalarim" count={data.proposals.length} empty="Hali ariza yo'q.">
                {data.proposals.map(p => <Row key={p.id} href={`/orders/${p.orderId}`} title={p.orderTitle} meta={`${som(p.proposedPrice)} · ${p.proposedDays} kun`}
                  right={p.status === "Accepted" ? "Qabul qilingan" : p.status === "Rejected" ? "Rad etilgan" : "Kutilmoqda"} />)}
              </Section>
            </div>
          )}
        </div>
      )}
    </Container>
  );
}
