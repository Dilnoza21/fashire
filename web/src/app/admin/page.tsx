"use client";

import { useCallback, useEffect, useState } from "react";
import { AlertTriangle, ArrowDownLeft, ArrowUpRight, Ban, Check, Crown, FileText, Gavel, MessageSquareWarning, RefreshCw, ShieldCheck, Undo2, Users, Wallet, X } from "lucide-react";
import type { LucideIcon } from "lucide-react";
import { api, errorMessage } from "@/lib/api";
import { money, useLang, useT } from "@/lib/i18n";
import type { ChatMessage, Contract } from "@/lib/types";
import { RoleGate } from "@/components/role-gate";
import { Container, ErrorState } from "@/components/ui";

interface Stats {
  finance: Record<string, number>;
  usersByRole: Record<string, number>; ordersByStatus: Record<string, number>; contractsByStatus: Record<string, number>;
  openDisputes: number; blockedMessages: number; activeProDesigners: number;
}
interface DisputeRow { id: string; contractId: string; openedByName: string; reason: string; status: string; adminNote: string | null; createdAt: string; resolvedAt: string | null }
interface DisputeDetail { dispute: DisputeRow; contract: Contract; messages: ChatMessage[]; originalFile: { url: string; fileName: string } | null }
interface Blocked { id: string; orderTitle: string; senderName: string; senderPhone: string; senderViolationCount: number; content: string; blockReason: string | null; sentAt: string }
interface UserRow { id: string; fullName: string; phoneNumber: string; role: string; violationCount: number; isChatMutedUntil: string | null }

const p2 = (n: number) => String(n).padStart(2, "0");
/** 14.12 · 07:26 — the same in every language (Chrome's uz-UZ month names come out as "M12"). */
const when = (iso: string) => { const d = new Date(iso); return `${p2(d.getDate())}.${p2(d.getMonth() + 1)} · ${p2(d.getHours())}:${p2(d.getMinutes())}`; };
const sum = (r: Record<string, number>) => Object.values(r).reduce((a, b) => a + b, 0);

function Panel({ title, icon: Icon, right, children, className = "" }: { title: string; icon: LucideIcon; right?: React.ReactNode; children: React.ReactNode; className?: string }) {
  return (
    <section className={`rounded-[26px] border border-white/80 bg-white/75 p-6 shadow-[0_24px_60px_-44px_rgba(14,14,17,0.5)] ${className}`}>
      <div className="mb-5 flex items-center justify-between gap-4">
        <h2 className="flex items-center gap-2.5 text-[20px] font-semibold"><Icon size={20} strokeWidth={1.75} aria-hidden />{title}</h2>
        {right}
      </div>
      {children}
    </section>
  );
}

function Empty({ title, body }: { title: string; body?: string }) {
  return (
    <div className="rounded-[18px] border border-dashed border-line-strong px-6 py-10 text-center">
      <div className="flex items-center justify-center gap-2 text-[15px] font-medium"><Check size={17} className="text-emerald-600" aria-hidden />{title}</div>
      {body && <p className="mx-auto mt-2 max-w-[44ch] text-[13px] text-muted">{body}</p>}
    </div>
  );
}

function DisputeDetailView({ id, onResolved }: { id: string; onResolved: () => void }) {
  const t = useT();
  const { lang } = useLang();
  const [d, setD] = useState<DisputeDetail | null>(null);
  const [err, setErr] = useState<string | null>(null);
  const [note, setNote] = useState("");
  const [confirm, setConfirm] = useState<"designer" | "client" | null>(null);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    setD(null); setErr(null); setConfirm(null); setNote("");
    api<DisputeDetail>(`/api/admin/disputes/${id}`).then(setD).catch(e => setErr(errorMessage(e)));
  }, [id]);

  const resolve = async (decision: "designer" | "client") => {
    setBusy(true); setErr(null);
    try { await api(`/api/admin/disputes/${id}/resolve`, { body: { decision, adminNote: note.trim() || null } }); onResolved(); }
    catch (e) { setErr(errorMessage(e)); setBusy(false); setConfirm(null); }
  };

  if (err && !d) return <p className="rounded-[16px] bg-red-50 p-4 text-[14px] text-red-800">{err}</p>;
  if (!d) return <div className="h-64 animate-pulse rounded-[20px] bg-paper-deep" />;
  const c = d.contract;
  const open = d.dispute.status === "Open";
  return (
    <div className="msg-in grid grid-cols-[1fr_1.1fr] gap-5">
      <div className="space-y-4">
        <div className="rounded-[20px] bg-paper-deep/70 p-5">
          <div className="text-[12px] text-muted">{t.admin.contract}</div>
          <div className="mt-1 text-[17px] font-semibold">{c.orderTitle}</div>
          <dl className="mt-4 grid grid-cols-2 gap-3 text-[14px]">
            <div><dt className="text-[12px] text-muted">{t.admin.client}</dt><dd className="font-medium">{c.clientName}</dd></div>
            <div><dt className="text-[12px] text-muted">{t.admin.designer}</dt><dd className="font-medium">{c.designerName}</dd></div>
            <div><dt className="text-[12px] text-muted">{t.admin.amount}</dt><dd className="font-medium tabular-nums">{money(c.totalAmount, lang)}</dd></div>
            <div><dt className="text-[12px] text-muted">{t.admin.commission}</dt><dd className="font-medium tabular-nums">{c.commissionPercent}% · {money(c.commissionAmount, lang)}</dd></div>
          </dl>
          <div className="mt-4 rounded-[14px] bg-white p-3 text-[14px]"><span className="text-muted">{t.admin.reason}: </span>{d.dispute.reason}</div>
        </div>
        <div className="overflow-hidden rounded-[20px] bg-paper-deep">
          {c.watermarkedPreviewUrl
            ? <img src={c.watermarkedPreviewUrl} alt={t.admin.preview} className="aspect-[4/3] w-full object-cover" />
            : <div className="grid aspect-[4/3] place-items-center text-[14px] text-muted">{t.admin.noFile}</div>}
          <div className="flex items-center justify-between gap-3 bg-white/80 px-4 py-3 text-[13px]">
            <span className="text-muted">{t.admin.preview}</span>
            {d.originalFile && (
              <a href={d.originalFile.url} target="_blank" rel="noreferrer" className="inline-flex items-center gap-1.5 font-medium text-accent hover:underline">
                <FileText size={15} aria-hidden />{t.admin.original}<ArrowUpRight size={14} aria-hidden />
              </a>
            )}
          </div>
        </div>
      </div>
      <div className="flex min-h-0 flex-col">
        <div className="text-[13px] font-medium text-muted">{t.admin.chat}</div>
        <div className="mt-2 max-h-[340px] min-h-[200px] flex-1 space-y-2 overflow-y-auto rounded-[20px] bg-paper-deep/60 p-4">
          {d.messages.length === 0 && <p className="py-8 text-center text-[13px] text-muted">{t.admin.noChat}</p>}
          {d.messages.map(m => {
            const fromClient = m.senderId === c.clientId;
            return (
              <div key={m.id} className={`flex ${fromClient ? "justify-start" : "justify-end"}`}>
                <div className={`max-w-[80%] rounded-[16px] px-3.5 py-2 text-[14px] ${m.isBlocked ? "bg-red-50 text-red-900 ring-1 ring-red-200" : fromClient ? "bg-white" : "bg-ink text-paper"}`}>
                  <div className={`mb-0.5 text-[11px] ${m.isBlocked ? "text-red-700" : fromClient ? "text-muted" : "text-paper/60"}`}>
                    {fromClient ? c.clientName : c.designerName} · {when(m.sentAt)}
                    {m.isBlocked && <> · <Ban size={11} className="inline" aria-hidden /> {t.admin.blockedTag}{m.blockReason ? ` (${t.admin.reasons[m.blockReason] ?? m.blockReason})` : ""}</>}
                  </div>
                  {m.content}
                </div>
              </div>
            );
          })}
        </div>
        {open ? (
          <div className="mt-4">
            <label className="block">
              <span className="mb-1.5 block text-[13px] text-muted">{t.admin.note}</span>
              <textarea value={note} onChange={e => setNote(e.target.value)} rows={2}
                className="w-full resize-none rounded-[16px] border border-line bg-white px-4 py-3 text-[14px] outline-none focus:ring-2 focus:ring-accent" />
            </label>
            {err && <p role="alert" className="mt-3 rounded-[14px] bg-red-50 px-4 py-3 text-[14px] text-red-800">{err}</p>}
            {confirm ? (
              <div className="msg-in mt-3 flex items-center gap-3 rounded-[18px] bg-amber-50 p-3 text-[14px] text-amber-950">
                <AlertTriangle size={18} className="shrink-0" aria-hidden />
                <span className="flex-1">{confirm === "designer" ? t.admin.confirmDesigner : t.admin.confirmClient}</span>
                <button onClick={() => setConfirm(null)} disabled={busy} aria-label={t.common.close} className="grid h-10 w-10 place-items-center rounded-full hover:bg-amber-100"><X size={17} aria-hidden /></button>
                <button onClick={() => resolve(confirm)} disabled={busy}
                  className="inline-flex h-10 items-center gap-2 rounded-full bg-ink px-4 font-medium text-paper transition-transform active:scale-[0.97] disabled:opacity-60">
                  {busy ? <span className="h-4 w-4 animate-spin rounded-full border-2 border-white border-t-transparent" /> : <Check size={16} aria-hidden />}
                  {confirm === "designer" ? t.admin.toDesigner : t.admin.toClient}
                </button>
              </div>
            ) : (
              <div className="mt-3 grid grid-cols-2 gap-3">
                <button onClick={() => setConfirm("designer")}
                  className="inline-flex h-12 items-center justify-center gap-2 rounded-full bg-ink text-[15px] font-medium text-paper transition-[background-color,transform] hover:bg-[#26262c] active:scale-[0.97]">
                  <ArrowUpRight size={18} aria-hidden />{t.admin.toDesigner}
                </button>
                <button onClick={() => setConfirm("client")}
                  className="sheen inline-flex h-12 items-center justify-center gap-2 rounded-full text-[15px] font-medium transition-transform hover:border-ink active:scale-[0.97]">
                  <Undo2 size={18} aria-hidden />{t.admin.toClient}
                </button>
              </div>
            )}
          </div>
        ) : (
          <p className="mt-4 rounded-[16px] bg-emerald-50 px-4 py-3 text-[14px] text-emerald-900">
            {t.admin.resolved[d.dispute.status] ?? d.dispute.status}{d.dispute.adminNote ? ` — ${d.dispute.adminNote}` : ""}
          </p>
        )}
      </div>
    </div>
  );
}

function Dashboard() {
  const t = useT();
  const { lang } = useLang();
  const [stats, setStats] = useState<Stats | null>(null);
  const [disputes, setDisputes] = useState<DisputeRow[] | null>(null);
  const [blocked, setBlocked] = useState<Blocked[] | null>(null);
  const [users, setUsers] = useState<UserRow[] | null>(null);
  const [onlyOpen, setOnlyOpen] = useState(true);
  const [selected, setSelected] = useState<string | null>(null);
  const [failed, setFailed] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);

  const load = useCallback(async () => {
    setLoading(true); setFailed(null);
    try {
      const [s, d, b, u] = await Promise.all([
        api<Stats>("/api/admin/stats"), api<DisputeRow[]>(`/api/admin/disputes?onlyOpen=${onlyOpen}`),
        api<Blocked[]>("/api/admin/blocked-messages?take=50"), api<UserRow[]>("/api/admin/users"),
      ]);
      setStats(s); setDisputes(d); setBlocked(b); setUsers(u);
      setSelected(cur => (cur && d.some(x => x.id === cur) ? cur : d.find(x => x.status === "Open")?.id ?? null));
    } catch (e) { setFailed(errorMessage(e)); }
    finally { setLoading(false); }
  }, [onlyOpen]);
  useEffect(() => { load(); }, [load]);

  const unmute = async (id: string) => {
    await api(`/api/admin/users/${id}/unmute`, { method: "POST" }).catch(() => {});
    load();
  };

  if (failed && !stats) return <Container className="py-16"><ErrorState title={t.common.loadFailed} message={failed} onRetry={load} /></Container>;
  const f = stats?.finance;
  const flagged = (users ?? []).filter(u => u.violationCount > 0 || u.isChatMutedUntil);

  return (
    <Container className="pb-8 pt-10">
      <div className="flex items-end justify-between gap-6">
        <div>
          <h1 className="display text-[56px] leading-none">{t.admin.title}</h1>
          <p className="mt-3 max-w-[60ch] text-[16px] text-ink-soft">{t.admin.lead}</p>
        </div>
        <button onClick={load} disabled={loading}
          className="sheen inline-flex h-11 items-center gap-2 rounded-full px-5 text-[14px] font-medium transition-transform hover:border-ink active:scale-[0.97]">
          <RefreshCw size={16} aria-hidden className={loading ? "animate-spin" : ""} />{t.admin.refresh}
        </button>
      </div>

      {/* Finance */}
      <div className="mt-8 grid grid-cols-4 gap-4">
        {!f ? [0, 1, 2, 3].map(i => <div key={i} className="h-[132px] animate-pulse rounded-[24px] bg-white/60" />) : (
          <>
            <div className="col-span-1 rounded-[24px] bg-ink p-6 text-paper">
              <div className="flex items-center gap-2 text-[13px] text-paper/70"><Wallet size={16} aria-hidden />{t.admin.fin.escrowTurnover}</div>
              <div className="display mt-4 text-[34px] tabular-nums">{money(f.escrowTurnover, lang)}</div>
              <div className="mt-1 text-[13px] text-paper/60">{t.admin.fin.escrowHeld}: {money(f.escrowHeld, lang)}</div>
            </div>
            <div className="rounded-[24px] bg-accent p-6 text-white">
              <div className="flex items-center gap-2 text-[13px] text-white/75"><ArrowDownLeft size={16} aria-hidden />{t.admin.fin.totalPlatformRevenue}</div>
              <div className="display mt-4 text-[34px] tabular-nums">{money(f.totalPlatformRevenue, lang)}</div>
              <div className="mt-1 text-[13px] text-white/70">{t.admin.fin.commissionRevenue}: {money(f.commissionRevenue, lang)}</div>
            </div>
            <div className="rounded-[24px] border border-white/80 bg-white/80 p-6">
              <div className="flex items-center gap-2 text-[13px] text-muted"><Crown size={16} aria-hidden />PRO · Top · Boost</div>
              <dl className="mt-3 space-y-1.5 text-[14px]">
                {(["proRevenue", "topOrderRevenue", "designerBoostRevenue"] as const).map(k => (
                  <div key={k} className="flex justify-between gap-3"><dt className="text-ink-soft">{t.admin.fin[k]}</dt><dd className="font-medium tabular-nums">{money(f[k], lang)}</dd></div>
                ))}
              </dl>
            </div>
            <div className="rounded-[24px] border border-white/80 bg-white/80 p-6">
              <div className="flex items-center gap-2 text-[13px] text-muted"><ArrowUpRight size={16} aria-hidden />{t.admin.fin.paidOutToDesigners}</div>
              <div className="display mt-4 text-[28px] tabular-nums">{money(f.paidOutToDesigners, lang)}</div>
              <div className="mt-1 text-[13px] text-muted">{t.admin.fin.refunded}: {money(f.refunded, lang)}</div>
            </div>
          </>
        )}
      </div>
      {stats && (
        <div className="mt-4 grid grid-cols-5 gap-4">
          {[
            [Users, t.admin.counts.users, sum(stats.usersByRole), Object.entries(stats.usersByRole).map(([k, v]) => `${v} ${t.admin.roles[k] ?? k}`).join(" · ")],
            [FileText, t.admin.counts.orders, sum(stats.ordersByStatus), Object.entries(stats.contractsByStatus).map(([k, v]) => `${v} ${(t.admin.status[k] ?? k).toLowerCase()}`).join(" · ")],
            [Gavel, t.admin.counts.disputes, stats.openDisputes, ""],
            [MessageSquareWarning, t.admin.counts.blocked, stats.blockedMessages, ""],
            [Crown, t.admin.counts.pro, stats.activeProDesigners, ""],
          ].map(([Icon, label, n, sub]) => {
            const I = Icon as LucideIcon;
            return (
              <div key={label as string} className="rounded-[20px] border border-white/80 bg-white/60 px-5 py-4">
                <div className="flex items-center gap-2 text-[13px] text-muted"><I size={15} aria-hidden />{label as string}</div>
                <div className="mt-1 text-[26px] font-semibold tabular-nums">{n as number}</div>
                {sub ? <div className="truncate text-[12px] text-muted">{sub as string}</div> : null}
              </div>
            );
          })}
        </div>
      )}

      {/* Disputes */}
      <Panel className="mt-8" title={t.admin.disputes} icon={Gavel} right={
        <div role="tablist" className="sheen inline-flex rounded-full p-1 text-[13px]">
          {[true, false].map(v => (
            <button key={String(v)} role="tab" aria-selected={onlyOpen === v} onClick={() => setOnlyOpen(v)}
              className={`rounded-full px-4 py-1.5 font-medium transition-colors duration-200 ${onlyOpen === v ? "bg-ink text-paper" : "text-ink-soft hover:text-ink"}`}>
              {v ? t.admin.onlyOpen : t.admin.all}
            </button>
          ))}
        </div>
      }>
        {!disputes ? <div className="h-32 animate-pulse rounded-[18px] bg-paper-deep" /> : disputes.length === 0 ? <Empty title={t.admin.noDisputes} body={t.admin.noDisputesBody} /> : (
          <div className="grid grid-cols-[320px_1fr] gap-5">
            <ul className="space-y-2">
              {disputes.map(x => {
                const on = x.id === selected;
                return (
                  <li key={x.id}>
                    <button onClick={() => setSelected(x.id)} aria-current={on ? "true" : undefined}
                      className={`w-full rounded-[18px] p-4 text-left transition-[background-color,transform] duration-200 active:scale-[0.98] ${on ? "bg-ink text-paper" : "bg-paper-deep/60 hover:bg-paper-deep"}`}>
                      <div className="flex items-center justify-between gap-2 text-[12px]">
                        <span className={`rounded-full px-2 py-0.5 font-medium ${x.status === "Open" ? "bg-amber-400 text-ink" : on ? "bg-white/15" : "bg-white"}`}>{t.admin.resolved[x.status] ?? x.status}</span>
                        <span className={on ? "text-paper/60" : "text-muted"}>{when(x.createdAt)}</span>
                      </div>
                      <div className="mt-2 line-clamp-2 text-[14px]">{x.reason}</div>
                      <div className={`mt-1 text-[12px] ${on ? "text-paper/60" : "text-muted"}`}>{t.admin.openedBy}: {x.openedByName}</div>
                    </button>
                  </li>
                );
              })}
            </ul>
            {selected ? <DisputeDetailView key={selected} id={selected} onResolved={load} /> : <div />}
          </div>
        )}
      </Panel>

      <div className="mt-8 grid grid-cols-[1.6fr_1fr] gap-6">
        {/* Anti-Leak journal */}
        <Panel title={t.admin.journal} icon={ShieldCheck}>
          {!blocked ? <div className="h-32 animate-pulse rounded-[18px] bg-paper-deep" /> : blocked.length === 0 ? <Empty title={t.admin.journalEmpty} /> : (
            <div className="overflow-hidden rounded-[18px] border border-line">
              <table className="w-full text-left text-[14px]">
                <thead className="bg-paper-deep/70 text-[12px] text-muted">
                  <tr><th className="px-4 py-2.5 font-medium">{t.admin.sender}</th><th className="px-4 py-2.5 font-medium">{t.admin.message}</th><th className="px-4 py-2.5 font-medium">{t.admin.reason}</th><th className="px-4 py-2.5 text-right font-medium">{t.admin.violations}</th></tr>
                </thead>
                <tbody className="divide-y divide-line">
                  {blocked.map(b => (
                    <tr key={b.id} className="align-top">
                      <td className="px-4 py-3"><div className="font-medium">{b.senderName}</div><div className="text-[12px] tabular-nums text-muted">{b.senderPhone}</div></td>
                      <td className="px-4 py-3"><div className="text-red-900">{b.content}</div><div className="mt-0.5 text-[12px] text-muted">{b.orderTitle} · {when(b.sentAt)}</div></td>
                      <td className="px-4 py-3"><span className="rounded-full bg-red-50 px-2.5 py-1 text-[12px] font-medium text-red-800">{b.blockReason ? t.admin.reasons[b.blockReason] ?? b.blockReason : "—"}</span></td>
                      <td className="px-4 py-3 text-right font-semibold tabular-nums">{b.senderViolationCount}/3</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </Panel>

        {/* Restricted users */}
        <Panel title={t.admin.users} icon={Ban}>
          {!users ? <div className="h-32 animate-pulse rounded-[18px] bg-paper-deep" /> : flagged.length === 0 ? <Empty title={t.admin.usersEmpty} /> : (
            <ul className="space-y-2">
              {flagged.map(u => {
                const muted = u.isChatMutedUntil && new Date(u.isChatMutedUntil) > new Date();
                return (
                  <li key={u.id} className="flex items-center gap-3 rounded-[18px] bg-paper-deep/60 p-4">
                    <div className="min-w-0 flex-1">
                      <div className="truncate font-medium">{u.fullName}</div>
                      <div className="text-[12px] text-muted">
                        {t.admin.roles[u.role] ?? u.role} · {t.admin.violations}: {u.violationCount}
                        {muted && <span className="text-red-700"> · {t.admin.mutedUntil(when(u.isChatMutedUntil!))}</span>}
                      </div>
                    </div>
                    <button onClick={() => unmute(u.id)}
                      className="inline-flex h-10 shrink-0 items-center gap-1.5 rounded-full border border-ink px-4 text-[13px] font-medium transition-[background-color,color,transform] hover:bg-ink hover:text-paper active:scale-[0.97]">
                      <Undo2 size={15} aria-hidden />{t.admin.unmute}
                    </button>
                  </li>
                );
              })}
            </ul>
          )}
        </Panel>
      </div>
    </Container>
  );
}

export default function AdminPage() {
  const t = useT();
  return <RoleGate allow={["Admin"] as const} deniedText={t.admin.lead}>{() => <Dashboard />}</RoleGate>;
}
