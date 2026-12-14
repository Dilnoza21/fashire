import type { ReactNode } from "react";

/** Decorative barcode, so the tag reads as a real garment label. */
function Barcode({ className = "" }: { className?: string }) {
  const bars = [2, 1, 1, 3, 1, 2, 1, 1, 2, 3, 1, 1, 2, 1, 3, 1, 2, 1, 1, 2, 1, 3, 2, 1];
  let x = 0;
  return (
    <svg aria-hidden viewBox="0 0 64 18" className={className} preserveAspectRatio="none">
      {bars.map((w, i) => { const r = i % 2 === 0 ? <rect key={i} x={x} width={w * 0.9} height="18" fill="currentColor" /> : null; x += w * 1.1; return r; })}
    </svg>
  );
}

/**
 * A garment hang-tag on a thread. The card itself never moves under the pointer; the tag swings (to upright) on hover
 * of its group, 300 ms, and stays still under reduced motion.
 */
export function HangTag({ children, tilt = -6, thread = 56, className = "", tone = "paper" }: {
  children: ReactNode; tilt?: number; thread?: number; className?: string; tone?: "paper" | "ink";
}) {
  return (
    <div className={`pointer-events-none flex flex-col items-center ${className}`}>
      <svg aria-hidden width="40" height={thread} viewBox={`0 0 40 ${thread}`} className="text-ink/70">
        <path d={`M20 0 C 6 ${thread * 0.35}, 34 ${thread * 0.6}, 20 ${thread}`} fill="none" stroke="currentColor" strokeWidth="1.2" />
      </svg>
      <div style={{ transform: `rotate(${tilt}deg)` }}
        className="-mt-3 origin-top transition-transform duration-300 ease-[cubic-bezier(0.16,1,0.3,1)] group-hover:!rotate-0 motion-reduce:transition-none">
        <div className={`hang-tag drop-shadow-[0_18px_22px_rgba(14,14,17,0.22)] ${tone === "ink" ? "bg-ink text-paper" : "bg-[#fbfbfa] text-ink"}`}>
          {children}
        </div>
      </div>
    </div>
  );
}

export function EscrowTag({ amount, unit, note }: { amount: string; unit: string; note: string }) {
  return (
    <div className="w-[214px] px-6 pb-5 pt-11">
      <div className="flex items-baseline justify-between">
        <span className="display wide text-[15px]">Fashire</span>
        <span className="text-[11px] text-muted">Escrow</span>
      </div>
      <div className="mt-5 border-t border-dashed border-line-strong pt-4">
        <div className="display text-[30px] leading-none tabular-nums">{amount}</div>
        <div className="mt-1 text-[12px] text-muted">{unit}</div>
      </div>
      <p className="mt-4 text-[12px] leading-snug text-ink-soft">{note}</p>
      <div className="mt-4 flex items-end justify-between gap-3">
        <Barcode className="h-6 w-28 text-ink" />
        <span className="rounded-full bg-accent px-2 py-0.5 text-[10px] font-semibold text-white">PREVIEW</span>
      </div>
    </div>
  );
}
