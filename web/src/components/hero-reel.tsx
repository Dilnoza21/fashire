"use client";

import { Pause, Play } from "lucide-react";
import { useEffect, useState } from "react";
import { useT } from "@/lib/i18n";

/** Pausable ambient motion for the home page: off under reduced motion and while the tab is hidden. */
export function useAmbient() {
  const [playing, setPlaying] = useState(true);
  const [hidden, setHidden] = useState(false);
  const [reduced, setReduced] = useState(false);
  useEffect(() => {
    const mq = matchMedia("(prefers-reduced-motion: reduce)");
    setReduced(mq.matches);
    const onMq = () => setReduced(mq.matches);
    const onVis = () => setHidden(document.hidden);
    mq.addEventListener("change", onMq); document.addEventListener("visibilitychange", onVis);
    return () => { mq.removeEventListener("change", onMq); document.removeEventListener("visibilitychange", onVis); };
  }, []);
  return { running: playing && !hidden && !reduced, playing, reduced, toggle: () => setPlaying(p => !p) };
}

/** Crossfading frame: each slide fades in (800 ms) while settling from a slight zoom. */
export function Crossfade({ slides, running, interval = 5000, className = "" }: { slides: string[]; running: boolean; interval?: number; className?: string }) {
  const [i, setI] = useState(0);
  useEffect(() => {
    if (!running) return;
    const id = setInterval(() => setI(n => (n + 1) % slides.length), interval);
    return () => clearInterval(id);
  }, [running, interval, slides.length]);
  return (
    <div aria-hidden className={`relative h-full w-full overflow-hidden ${className}`}>
      {slides.map((src, n) => (
        <img key={src} src={src} alt="" decoding="async" loading={n === 0 ? "eager" : "lazy"}
          className={`photo absolute inset-0 h-full w-full object-cover transition-[opacity,transform] ease-out motion-reduce:transition-none ${n === i ? "scale-100 opacity-100 [transition-duration:800ms,5000ms]" : "scale-[1.06] opacity-0 [transition-duration:800ms,0ms]"}`} />
      ))}
      <div className="absolute bottom-4 left-4 flex gap-1.5">
        {slides.map((s, n) => <span key={s} className={`h-1 rounded-full bg-white/90 transition-all duration-300 ${n === i ? "w-6" : "w-1.5 opacity-60"}`} />)}
      </div>
    </div>
  );
}

/** Slow drifting band of projects and sketches; duplicated once so the loop is seamless. */
export function Filmstrip({ images, running }: { images: string[]; running: boolean }) {
  const row = [...images, ...images];
  return (
    <div aria-hidden className="edge-fade pointer-events-none overflow-hidden">
      <div className="filmstrip flex w-max gap-3" data-paused={!running}>
        {row.map((src, n) => (
          <div key={n} className={`h-[150px] shrink-0 overflow-hidden rounded-[16px] bg-paper-deep ring-1 ring-black/5 ${n % 3 === 1 ? "w-[200px]" : "w-[120px]"}`}>
            <img src={src} alt="" loading="lazy" decoding="async" className="photo h-full w-full object-cover opacity-90" />
          </div>
        ))}
      </div>
    </div>
  );
}

export function AmbientToggle({ playing, onToggle, className = "" }: { playing: boolean; onToggle: () => void; className?: string }) {
  const t = useT();
  const label = playing ? t.home.pause : t.home.play;
  return (
    <button type="button" onClick={onToggle} aria-label={label} title={label} aria-pressed={!playing}
      className={`grid h-10 w-10 place-items-center rounded-full border border-white/80 bg-white/80 text-ink shadow-[0_8px_20px_-12px_rgba(14,14,17,0.5)] backdrop-blur-md transition-[background-color,transform] duration-200 hover:bg-white active:scale-[0.94] ${className}`}>
      {playing ? <Pause size={16} strokeWidth={2} aria-hidden /> : <Play size={16} strokeWidth={2} aria-hidden />}
    </button>
  );
}
