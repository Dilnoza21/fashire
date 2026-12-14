"use client";

import { useEffect, useRef } from "react";

/**
 * The user's silver satin wave as a living backdrop: it settles in on load (350 ms) and drifts a few pixels
 * toward the pointer, like silk catching air. Static under prefers-reduced-motion; paused when off screen.
 */
export function SatinWave({ className = "", drift = 14 }: { className?: string; drift?: number }) {
  const ref = useRef<HTMLDivElement>(null);
  useEffect(() => {
    const el = ref.current;
    if (!el || matchMedia("(prefers-reduced-motion: reduce)").matches) return;
    let tx = 0, ty = 0, x = 0, y = 0, raf = 0, visible = true;
    const onMove = (e: PointerEvent) => {
      tx = (e.clientX / innerWidth - 0.5) * drift;
      ty = (e.clientY / innerHeight - 0.5) * drift * 0.5;
      if (!raf && visible) raf = requestAnimationFrame(tick);
    };
    const tick = () => {
      x += (tx - x) * 0.08; y += (ty - y) * 0.08;
      el.style.transform = `translate3d(${x.toFixed(2)}px, ${y.toFixed(2)}px, 0)`;
      raf = Math.abs(tx - x) > 0.05 || Math.abs(ty - y) > 0.05 ? requestAnimationFrame(tick) : 0;
    };
    const io = new IntersectionObserver(([e]) => { visible = e.isIntersecting; });
    io.observe(el);
    addEventListener("pointermove", onMove, { passive: true });
    return () => { removeEventListener("pointermove", onMove); io.disconnect(); cancelAnimationFrame(raf); };
  }, [drift]);
  return (
    <div aria-hidden className={`pointer-events-none animate-[satin-in_350ms_cubic-bezier(0.16,1,0.3,1)_both] ${className}`}>
      {/* Entrance animates the wrapper; the drift transform lives on the child so the two never fight. */}
      <div ref={ref} className="satin h-full w-full will-change-transform" />
    </div>
  );
}
