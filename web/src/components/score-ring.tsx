"use client";

import { useEffect, useState } from "react";

/** Thin accent ring that draws itself to the match score; the number sits in the serif display face. */
export function ScoreRing({ score, size = 120, delay = 0 }: { score: number; size?: number; delay?: number }) {
  const [shown, setShown] = useState(0);
  const r = size / 2 - 3;
  const c = 2 * Math.PI * r;
  useEffect(() => {
    let raf = 0;
    const start = performance.now() + delay;
    const tick = (t: number) => {
      const k = Math.min(Math.max((t - start) / 1100, 0), 1);
      setShown(Math.round(score * (1 - Math.pow(1 - k, 3))));
      if (k < 1) raf = requestAnimationFrame(tick);
    };
    raf = requestAnimationFrame(tick);
    return () => cancelAnimationFrame(raf);
  }, [score, delay]);

  return (
    <div className="relative shrink-0" style={{ width: size, height: size }}>
      <svg width={size} height={size} className="-rotate-90">
        <circle cx={size / 2} cy={size / 2} r={r} fill="none" stroke="var(--color-line)" strokeWidth="1" />
        <circle cx={size / 2} cy={size / 2} r={r} fill="none" stroke="var(--color-accent)" strokeWidth="2"
          strokeDasharray={c} strokeDashoffset={c * (1 - shown / 100)} />
      </svg>
      <div className="absolute inset-0 flex flex-col items-center justify-center">
        <span className="display text-accent" style={{ fontSize: size * 0.36 }}>{shown}</span>
        <span className="eyebrow -mt-0.5 !text-[9px]">moslik</span>
      </div>
    </div>
  );
}
