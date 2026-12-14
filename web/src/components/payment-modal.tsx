"use client";

import { useState } from "react";
import { som } from "@/lib/format";
import { Button, Eyebrow, Notice } from "./ui";

type Provider = "PaymeSandbox" | "ClickSandbox";

/** Sandbox checkout: choose Payme or Click, confirm once. The real gateways plug in behind the same API. */
export function PaymentModal({ amount, purpose, onPay, onClose }: {
  amount: number; purpose: string; onPay: (p: Provider) => Promise<void>; onClose: () => void;
}) {
  const [provider, setProvider] = useState<Provider>("PaymeSandbox");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const pay = async () => {
    setBusy(true); setError(null);
    try { await onPay(provider); } catch (e) { setError(e instanceof Error ? e.message : "To'lov amalga oshmadi"); setBusy(false); }
  };
  return (
    <div className="fixed inset-0 z-50 flex animate-fade items-center justify-center bg-ink/40 backdrop-blur-[2px]" onClick={onClose}>
      <div className="w-[520px] animate-rise rounded-[24px] border rule bg-white/60 bg-paper" onClick={e => e.stopPropagation()}>
        <div className="flex items-center justify-between border-b rule px-8 py-4">
          <Eyebrow className="!text-ink">Kafolatli to&apos;lov · Escrow</Eyebrow>
          <button onClick={onClose} className="text-xl leading-none text-muted hover:text-ink" aria-label="Yopish">×</button>
        </div>
        <div className="px-8 py-9">
          <Eyebrow>{purpose}</Eyebrow>
          <div className="display mt-3 text-[52px] leading-none">{som(amount)}</div>
          <p className="mt-5 text-[14px] leading-relaxed text-ink-soft">
            Pul platformada muzlatiladi. Dizayner faqat siz ishni tasdiqlaganingizdan keyin oladi; nizo bo&apos;lsa admin hal qiladi.
          </p>
          <div className="mt-8 grid grid-cols-2 gap-3">
            {(["PaymeSandbox", "ClickSandbox"] as const).map(p => (
              <button key={p} onClick={() => setProvider(p)}
                className={`rounded-2xl border px-5 py-5 text-left transition-colors ${provider === p ? "border-ink bg-ink text-paper" : "rule hover:border-ink"}`}>
                <span className="display block px-5 text-[26px]">{p === "PaymeSandbox" ? "Payme" : "Click"}</span>
                <span className={`block px-5 text-[11px] ${provider === p ? "text-paper/70" : "text-muted"}`}>Sandbox</span>
              </button>
            ))}
          </div>
          {error && <div className="mt-6"><Notice>{error}</Notice></div>}
          <Button variant="accent" className="mt-8 h-14 w-full" onClick={pay} busy={busy}>To&apos;lash · {som(amount)}</Button>
          <p className="eyebrow mt-4 text-center !text-[10px]">Demo rejim · haqiqiy pul yechilmaydi</p>
        </div>
      </div>
    </div>
  );
}
