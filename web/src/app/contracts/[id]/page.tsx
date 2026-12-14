"use client";

import { useEffect, useRef, useState } from "react";
import Link from "next/link";
import { useParams } from "next/navigation";
import { api, errorMessage } from "@/lib/api";
import { useRequireAuth } from "@/lib/use-auth";
import { useLoad } from "@/lib/use-load";
import type { Contract, DeliverableLink } from "@/lib/types";
import { dateTime, som } from "@/lib/format";
import { Button, Container, ErrorState, Eyebrow, Notice, PageLoading, VerifiedMark } from "@/components/ui";
import { PaymentModal } from "@/components/payment-modal";

const STEPS = [
  { key: "AwaitingFunding", label: "To'lov kutilmoqda" },
  { key: "Funded", label: "Escrow'da" },
  { key: "Submitted", label: "Ish topshirildi" },
  { key: "Approved", label: "Tasdiqlandi" },
] as const;

function Timeline({ c }: { c: Contract }) {
  const alt = c.status === "Disputed" || c.status === "Refunded";
  const idx = alt ? 2 : STEPS.findIndex(s => s.key === c.status);
  const dates = [c.createdAt, c.fundedAt, c.submittedAt, c.approvedAt];
  return (
    <ol className="grid grid-cols-4">
      {STEPS.map((s, i) => {
        const done = i < idx || (i === idx && c.status === "Approved");
        const current = i === idx && !done;
        return (
          <li key={s.key} className="relative pt-6">
            <div className={`absolute left-0 right-0 top-0 h-px ${i <= idx ? "bg-ink" : "bg-line"}`} />
            <div className={`absolute -top-[4px] left-0 h-[9px] w-[9px] rounded-full border ${current ? "border-accent bg-accent" : done ? "border-ink bg-ink" : "border-line-strong bg-paper"}`} />
            <div className={`text-[14px] font-medium ${current ? "text-accent" : done ? "text-ink" : "text-muted"}`}>
              {i === 3 && alt ? (c.status === "Disputed" ? "Nizo ochilgan" : "Mijozga qaytarildi") : s.label}
            </div>
            <div className="mt-1.5 text-[12px] text-muted">{dates[i] && i <= idx ? dateTime(dates[i]) : " "}</div>
          </li>
        );
      })}
    </ol>
  );
}

function Originality({ c }: { c: Contract }) {
  const w = c.originalityWarning;
  if (!w) return (
    <div className="flex animate-rise items-start gap-6 border border-ok/40 bg-ok-wash px-8 py-7">
      <div className="display text-[34px] leading-none text-ok">Original</div>
      <p className="text-[14px] leading-relaxed text-ink-soft">
        Topshirilgan rasm platformadagi boshqa dizaynerlarning barcha portfolio ishlari va topshiriqlari bilan perceptual hash orqali solishtirildi.
        O&apos;xshash ish topilmadi.
      </p>
    </div>
  );
  return (
    <div className="animate-rise border border-accent bg-accent-wash">
      <div className="flex items-center justify-between border-b border-accent/30 px-8 py-4">
        <Eyebrow className="!text-accent">Originallik tekshiruvi · ogohlantirish</Eyebrow>
        <span className="eyebrow !text-accent">Pul o&apos;tkazilishidan oldin</span>
      </div>
      <div className="grid grid-cols-[1fr_180px] gap-8 px-8 py-7">
        <div>
          <div className="display text-[56px] leading-none text-accent">{w.similarityPercent}%</div>
          <div className="eyebrow mt-2">o&apos;xshashlik · {w.similarWorkTitle ?? "boshqa ish"}</div>
          <p className="mt-5 text-[15px] leading-relaxed">{w.message}</p>
        </div>
        {w.similarWorkImageUrl && (
          <figure>
            <img src={w.similarWorkImageUrl} alt="" className="aspect-[3/4] w-full border border-accent/40 object-cover" />
            <figcaption className="eyebrow mt-2 !text-[10px]">Platformadagi asl ish</figcaption>
          </figure>
        )}
      </div>
    </div>
  );
}

function Deliverable({ c, isDesigner, onChange }: { c: Contract; isDesigner: boolean; onChange: () => void }) {
  const input = useRef<HTMLInputElement>(null);
  const [file, setFile] = useState<File | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const submit = async () => {
    if (!file) return;
    setBusy(true); setError(null);
    const form = new FormData(); form.append("file", file);
    try { await api(`/api/contracts/${c.id}/submit`, { form }); setFile(null); onChange(); }
    catch (e) { setError(errorMessage(e)); } finally { setBusy(false); }
  };

  if (c.watermarkedPreviewUrl) return (
    <figure className="animate-fade">
      <div className="relative rounded-[24px] border rule bg-white/60 bg-paper-deep p-6">
        <img src={c.watermarkedPreviewUrl} alt="Suv belgili preview" className="mx-auto max-h-[640px] w-auto" />
        <span className="absolute left-0 top-0 m-3 rounded-full bg-ink px-3 py-1.5 text-[12px] font-medium text-paper">Preview · Escrow</span>
      </div>
      <figcaption className="mt-3 flex justify-between text-[13px] text-muted">
        <span>Suv belgili, past sifatli nusxa. Asl fayl tasdiqdan keyin ochiladi.</span><span>{c.deliverableFileName}</span>
      </figcaption>
    </figure>
  );

  if (c.previewStatus === "Processing") return (
    <div className="flex aspect-[4/3] flex-col items-center justify-center gap-6 border rule bg-paper-deep">
      <div className="relative h-px w-56 overflow-hidden bg-line"><div className="absolute inset-y-0 w-1/4 animate-scan bg-accent" /></div>
      <Eyebrow>Suv belgisi qo&apos;yilmoqda · originallik tekshirilmoqda</Eyebrow>
    </div>
  );

  if (isDesigner && c.status === "Funded") return (
    <div>
      <input ref={input} type="file" hidden accept="image/*,.pdf,.zip,.dxf,.plt" onChange={e => setFile(e.target.files?.[0] ?? null)} />
      <button onClick={() => input.current?.click()} onDragOver={e => e.preventDefault()} onDrop={e => { e.preventDefault(); setFile(e.dataTransfer.files[0] ?? null); }}
        className="flex aspect-[4/3] w-full flex-col items-center justify-center rounded-[24px] border border-dashed border-line-strong transition-colors hover:border-ink">
        <span className="display text-[44px]">{file ? file.name : "Tayyor ishni yuklang"}</span>
        <span className="mt-3 text-[14px] text-muted">{file ? `${(file.size / 1024 / 1024).toFixed(1)} MB · boshqa fayl tanlash uchun bosing` : "Rasm ustiga avtomatik ravishda \"PREVIEW — ESCROW\" suv belgisi qo'yiladi"}</span>
      </button>
      {error && <div className="mt-4"><Notice>{error}</Notice></div>}
      <Button className="mt-6" onClick={submit} busy={busy} disabled={!file}>Ishni topshirish</Button>
    </div>
  );

  const text = c.status === "AwaitingFunding" ? "Buyurtmachi escrow'ga to'laganidan keyin dizayner ishni shu yerga topshiradi."
    : c.status === "Funded" ? "Pul escrow'da. Dizayner ishni topshirishini kutmoqdamiz." : "Preview mavjud emas.";
  return (
    <div className="flex aspect-[4/3] items-center justify-center border rule bg-paper-deep px-16 text-center">
      <p className="display max-w-md text-[28px] italic leading-snug text-ink-soft">{text}</p>
    </div>
  );
}

export default function ContractPage() {
  const { id } = useParams<{ id: string }>();
  const session = useRequireAuth();
  const { data: c, error, loading, reload, setData } = useLoad(() => api<Contract>(`/api/contracts/${id}`), [id], !!session);
  const [paying, setPaying] = useState(false);
  const [busy, setBusy] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);
  const [disputeOpen, setDisputeOpen] = useState(false);
  const [reason, setReason] = useState("");
  const [link, setLink] = useState<DeliverableLink | null>(null);

  // The watermark + originality check run in a background job: poll until the preview is ready.
  useEffect(() => {
    if (c?.previewStatus !== "Processing") return;
    const t = setInterval(async () => { try { setData(await api<Contract>(`/api/contracts/${id}`)); } catch { /* keep polling */ } }, 1500);
    return () => clearInterval(t);
  }, [c?.previewStatus, id, setData]);

  if (!session || (loading && !c)) return <PageLoading />;
  if (error || !c) return <Container className="py-24"><ErrorState title="Bitimni ochib bo'lmadi" message={error ?? undefined} onRetry={reload} /></Container>;

  const isClient = session.user.id === c.clientId;
  const isDesigner = session.user.id === c.designerId;
  const peer = isClient ? c.designerId : c.clientId;

  const act = async (key: string, fn: () => Promise<unknown>) => {
    setBusy(key); setActionError(null);
    try { await fn(); await reload(); } catch (e) { setActionError(errorMessage(e)); } finally { setBusy(null); }
  };

  return (
    <Container className="py-16">
      <header className="grid grid-cols-12 gap-12">
        <div className="col-span-8 stagger">
          <span className="rounded-full bg-white/70 px-3 py-1 text-[13px] font-medium ring-1 ring-black/5">Bitim FSH—{c.id.slice(0, 6).toUpperCase()}</span>
          <h1 className="display mt-5 text-[60px]">{c.orderTitle}</h1>
          <div className="mt-6 flex gap-12 text-[15px]">
            <div><span className="eyebrow mr-3">Buyurtmachi</span>{c.clientName}</div>
            <div><span className="eyebrow mr-3">Dizayner</span><Link href={`/designers/${c.designerId}`} className="link-underline">{c.designerName}</Link></div>
          </div>
        </div>
        <div className="col-span-4 flex items-end justify-end">
          {(isClient || isDesigner) && <Link href={`/chat/${c.orderId}?peer=${peer}`} className="eyebrow rounded-[24px] border rule bg-white/60 px-6 py-3.5 !text-ink transition-colors hover:bg-ink hover:!text-paper">Chatni ochish →</Link>}
        </div>
      </header>

      <div className="mt-14"><Timeline c={c} /></div>

      <div className="mt-16 grid grid-cols-12 gap-14">
        <section className="col-span-8 space-y-8">
          <Deliverable c={c} isDesigner={isDesigner} onChange={reload} />
          {c.previewStatus === "Ready" && <Originality c={c} />}
          {c.dispute && (
            <div className="border-l rule bg-paper-deep px-8 py-6">
              <Eyebrow>Nizo · {c.dispute.status === "Open" ? "admin ko'rib chiqmoqda" : "hal qilingan"}</Eyebrow>
              <p className="mt-3 text-[15px]">{c.dispute.reason}</p>
              {c.dispute.adminNote && <p className="mt-3 text-[14px] text-muted">Admin: {c.dispute.adminNote}</p>}
            </div>
          )}
        </section>

        <aside className="col-span-4 self-start">
          <div className="rounded-[24px] border rule bg-white/60">
            <div className="border-b rule px-7 py-4"><Eyebrow className="!text-ink">Hisob-kitob</Eyebrow></div>
            <dl className="px-7">
              <div className="flex items-baseline justify-between border-b rule py-5"><dt className="eyebrow">Bitim summasi</dt><dd className="display text-[26px]">{som(c.totalAmount)}</dd></div>
              <div className="flex items-baseline justify-between border-b rule py-5">
                <dt className="eyebrow">Platforma komissiyasi · {c.commissionPercent}%</dt><dd className="whitespace-nowrap text-[17px] text-muted">− {som(c.commissionAmount)}</dd>
              </div>
              <div className="py-6">
                <dt className="eyebrow">Dizaynerga o&apos;tadi</dt>
                <dd className="display mt-2 text-[44px] leading-none text-accent">{som(c.designerNetAmount)}</dd>
                <p className="mt-3 text-[12px] leading-relaxed text-muted">
                  {c.commissionPercent <= 5 ? "PRO dizayner: komissiya 5%." : "Oddiy dizayner: komissiya 10%. PRO akkauntda 5%."}
                </p>
              </div>
            </dl>
          </div>

          <div className="mt-8 space-y-3">
            {actionError && <Notice>{actionError}</Notice>}
            {isClient && c.status === "AwaitingFunding" && (
              <Button variant="accent" className="h-14 w-full" onClick={() => setPaying(true)}>Escrow&apos;ga to&apos;lash</Button>
            )}
            {isClient && c.status === "Submitted" && (
              <>
                <Button variant="accent" className="h-14 w-full" busy={busy === "approve"} disabled={c.previewStatus === "Processing"}
                  onClick={() => act("approve", () => api(`/api/contracts/${c.id}/approve`, { method: "POST" }))}>Qabul qilish va pulni o&apos;tkazish</Button>
                {!disputeOpen ? (
                  <Button variant="ghost" className="w-full" onClick={() => setDisputeOpen(true)}>Nizo ochish</Button>
                ) : (
                  <div className="animate-rise space-y-3 border rule p-5">
                    <textarea rows={3} value={reason} onChange={e => setReason(e.target.value)} placeholder="Nizo sababi"
                      className="w-full resize-none rounded-2xl border border-line bg-white/70 px-4 py-2 text-[15px] outline-none focus:border-ink" />
                    <Button variant="ghost" className="w-full" busy={busy === "dispute"} disabled={reason.trim().length < 5}
                      onClick={() => act("dispute", () => api(`/api/contracts/${c.id}/dispute`, { body: { reason } }))}>Nizoni yuborish</Button>
                  </div>
                )}
                {c.autoReleaseAt && <p className="pt-2 text-[12px] text-muted">Javob bo&apos;lmasa, pul {dateTime(c.autoReleaseAt)} da avtomatik o&apos;tkaziladi.</p>}
              </>
            )}
            {c.status === "Approved" && (
              <div className="space-y-5">
                <VerifiedMark label="Bitim yakunlandi · dizayner portfoliosiga tasdiqlangan ish qo'shildi" />
                {c.hasDeliverable && (link ? (
                  <a href={link.url} target="_blank" rel="noreferrer" className="flex h-14 items-center justify-center rounded-full bg-ink text-[15px] font-medium text-paper hover:bg-accent">Asl faylni yuklab olish</a>
                ) : (
                  <Button className="h-14 w-full" busy={busy === "link"}
                    onClick={() => act("link", async () => setLink(await api<DeliverableLink>(`/api/contracts/${c.id}/deliverable`)))}>Asl faylni ochish</Button>
                ))}
              </div>
            )}
          </div>
        </aside>
      </div>

      {paying && (
        <PaymentModal amount={c.totalAmount} purpose="Escrow depoziti" onClose={() => setPaying(false)}
          onPay={async provider => { await api(`/api/contracts/${c.id}/fund`, { body: { provider } }); setPaying(false); await reload(); }} />
      )}
    </Container>
  );
}
