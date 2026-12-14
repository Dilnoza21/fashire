"use client";

import { useRef, useState } from "react";
import { useRouter } from "next/navigation";
import { api, errorMessage, withMinDuration } from "@/lib/api";
import { useRequireAuth } from "@/lib/use-auth";
import type { CreateOrderResult, StructuredTz } from "@/lib/types";
import { som } from "@/lib/format";
import { AiThinking, Button, Container, Eyebrow, Notice, PageLoading } from "@/components/ui";
import { TechPackSheet, techPackTitle } from "@/components/tech-pack-sheet";

const SAMPLE = "Ayollar uchun kuzgi palto, oversize siluet, 42–52 o'lchamlar, 50 dona partiya. Lekala va gradatsiya kerak, texnologik karta bilan.";
const STEPS = ["Matn o'qilmoqda", "Kiyim turi va siluet aniqlanmoqda", "O'lchamlar va partiya hajmi", "Kerakli ishlar va murakkablik", "Bozor narxi hisoblanmoqda", "Yetishmayotgan ma'lumotlar tekshirilmoqda"];
const TOP_PRICE = 29000;

export default function NewOrderPage() {
  const session = useRequireAuth(["Client"]);
  const router = useRouter();
  const fileRef = useRef<HTMLInputElement>(null);
  const [text, setText] = useState(SAMPLE);
  const [sketch, setSketch] = useState<{ url: string; base64: string; type: string; name: string } | null>(null);
  const [tz, setTz] = useState<StructuredTz | null>(null);
  const [analyzing, setAnalyzing] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [budget, setBudget] = useState(0);
  const [days, setDays] = useState(14);
  const [title, setTitle] = useState("");
  const [top, setTop] = useState(false);
  const [provider, setProvider] = useState<"PaymeSandbox" | "ClickSandbox">("PaymeSandbox");
  const [placing, setPlacing] = useState(false);

  if (!session) return <PageLoading />;

  const pickSketch = (f: File | undefined) => {
    if (!f) return;
    if (f.size > 5 * 1024 * 1024) { setError("Rasm 5 MB dan oshmasligi kerak"); return; }
    const reader = new FileReader();
    reader.onload = () => {
      const url = String(reader.result);
      setSketch({ url, base64: url.split(",")[1], type: f.type, name: f.name });
    };
    reader.readAsDataURL(f);
  };

  const analyze = async () => {
    setAnalyzing(true); setError(null); setTz(null);
    try {
      const r = await withMinDuration(api<StructuredTz>("/api/orders/generate-tz", {
        body: { text, imageBase64: sketch?.base64, imageContentType: sketch?.type },
      }), 3200);
      setTz(r);
      setTitle(techPackTitle(r));
      setBudget(r.techPack?.estimatedPriceUzsMax ?? r.suggestedBudgetUzs ?? 1_000_000);
      setDays(r.suggestedDeadlineDays ?? 14);
      setTimeout(() => document.getElementById("techpack")?.scrollIntoView({ behavior: "smooth", block: "start" }), 50);
    } catch (e) { setError(errorMessage(e)); }
    finally { setAnalyzing(false); }
  };

  const place = async () => {
    if (!tz) return;
    setPlacing(true); setError(null);
    try {
      const r = await api<CreateOrderResult>("/api/orders", {
        body: { title, rawDescription: text, budgetAmount: budget, deadlineDays: days, structuredTz: tz, makeUrgentTop: top, provider: top ? provider : null, topDurationDays: 7 },
      });
      router.push(`/orders/${r.order.id}?new=1`);
    } catch (e) { setError(errorMessage(e)); setPlacing(false); }
  };

  return (
    <Container className="py-16">
      <div className="grid grid-cols-12 gap-x-12 border-b rule pb-12">
        <div className="col-span-7 stagger">
          <Eyebrow>Yangi buyurtma · 01</Eyebrow>
          <h1 className="display mt-5 text-[76px]">Bir gap yozing.<br /><em className="text-accent">AI tech pack</em> tuzadi.</h1>
        </div>
        <p className="col-span-4 col-start-9 self-end text-[16px] leading-relaxed text-ink-soft">
          Oddiy so&apos;zlar bilan nima kerakligini yozing. AI uni kiyim turi, siluet, o&apos;lchamlar, kerakli ishlar va narx bilan tuzilgan texnik
          hujjatga aylantiradi — va nimani aniqlashtirish kerakligini ochiq aytadi.
        </p>
      </div>

      <div className="mt-12 grid grid-cols-12 gap-12">
        <section className="col-span-8">
          <label htmlFor="brief" className="eyebrow">Buyurtma tavsifi</label>
          <textarea id="brief" value={text} onChange={e => setText(e.target.value)} rows={3}
            className="display mt-4 w-full resize-none border-b border-line-strong bg-transparent pb-6 text-[30px] leading-snug outline-none transition-colors focus:border-ink" />
          <div className="mt-3 flex justify-between text-[12px] text-muted"><span>Masalan: kiyim, kim uchun, o&apos;lchamlar, partiya, qanday ish kerak</span><span>{text.length} belgi</span></div>
        </section>

        <aside className="col-span-4">
          <span className="eyebrow">Eskiz yoki referens · ixtiyoriy</span>
          <input ref={fileRef} type="file" accept="image/jpeg,image/png,image/webp" hidden onChange={e => pickSketch(e.target.files?.[0])} />
          {sketch ? (
            <div className="mt-4 animate-fade">
              <img src={sketch.url} alt="" className="aspect-[4/3] w-full border rule object-cover" />
              <div className="mt-3 flex justify-between text-[13px]"><span className="truncate text-muted">{sketch.name}</span>
                <button onClick={() => setSketch(null)} className="eyebrow link-underline !text-ink">Olib tashlash</button></div>
            </div>
          ) : (
            <button onClick={() => fileRef.current?.click()}
              onDragOver={e => e.preventDefault()} onDrop={e => { e.preventDefault(); pickSketch(e.dataTransfer.files[0]); }}
              className="mt-4 flex aspect-[16/9] w-full flex-col items-center justify-center border border-dashed border-line-strong text-muted transition-colors hover:border-ink hover:text-ink">
              <span className="display text-5xl font-light">+</span>
              <span className="mt-3 text-[13px]">Eskizni shu yerga tashlang yoki tanlang</span>
              <span className="eyebrow mt-1 !text-[10px]">JPG · PNG · WEBP, 5 MB gacha</span>
            </button>
          )}
        </aside>
      </div>

      <div className="mt-10 flex items-center gap-6">
        <Button variant="accent" onClick={analyze} busy={analyzing} disabled={text.trim().length < 10} className="h-14 px-12">AI tahlil</Button>
        {tz && !analyzing && <span className="eyebrow animate-fade">Tahlil tayyor · pastda</span>}
      </div>
      {error && <div className="mt-6 max-w-2xl"><Notice>{error}</Notice></div>}

      <div id="techpack" className="scroll-mt-28">
        {analyzing && <div className="mt-14"><AiThinking steps={STEPS} /></div>}
        {tz && !analyzing && (
          <div className="mt-14 grid grid-cols-12 gap-12">
            <div className="col-span-8"><TechPackSheet tz={tz} sketchUrl={sketch?.url} /></div>

            <aside className="col-span-4 animate-rise self-start [animation-delay:300ms] sticky top-28">
              <Eyebrow>Joylashdan oldin</Eyebrow>
              <div className="mt-6 space-y-7">
                <label className="block"><span className="eyebrow">Sarlavha</span>
                  <input value={title} onChange={e => setTitle(e.target.value)} className="mt-2 w-full border-b border-line-strong bg-transparent py-2 text-[17px] outline-none focus:border-ink" /></label>
                <div className="grid grid-cols-2 gap-6">
                  <label className="block"><span className="eyebrow">Byudjet, so&apos;m</span>
                    <input type="number" value={budget} min={50000} step={50000} onChange={e => setBudget(Number(e.target.value))}
                      className="mt-2 w-full border-b border-line-strong bg-transparent py-2 text-[17px] outline-none focus:border-ink" />
                    <span className="mt-1.5 block text-[12px] text-muted">{som(budget)}</span></label>
                  <label className="block"><span className="eyebrow">Muddat, kun</span>
                    <input type="number" value={days} min={1} max={180} onChange={e => setDays(Number(e.target.value))}
                      className="mt-2 w-full border-b border-line-strong bg-transparent py-2 text-[17px] outline-none focus:border-ink" /></label>
                </div>

                <label className={`flex cursor-pointer gap-4 border p-5 transition-colors ${top ? "border-accent bg-accent-wash" : "rule hover:border-ink"}`}>
                  <input type="checkbox" checked={top} onChange={e => setTop(e.target.checked)} className="mt-1 accent-[#7a1f2b]" />
                  <span>
                    <span className="block text-[12px] font-medium uppercase tracking-[0.18em]">Shoshilinch / Top qilish</span>
                    <span className="mt-1 block text-[13px] text-ink-soft">Lentaning eng tepasida 7 kun · {som(TOP_PRICE)}</span>
                  </span>
                </label>
                {top && (
                  <div className="grid animate-fade grid-cols-2 gap-3">
                    {(["PaymeSandbox", "ClickSandbox"] as const).map(p => (
                      <button key={p} onClick={() => setProvider(p)}
                        className={`border py-3 text-[12px] uppercase tracking-[0.18em] ${provider === p ? "border-ink bg-ink text-paper" : "rule text-muted"}`}>
                        {p === "PaymeSandbox" ? "Payme" : "Click"}
                      </button>
                    ))}
                  </div>
                )}

                <Button className="h-14 w-full" onClick={place} busy={placing} disabled={!title.trim() || budget <= 0}>Buyurtmani joylash</Button>
                <p className="text-[12px] leading-relaxed text-muted">Joylangandan so&apos;ng AI portfolio asosida eng mos dizaynerlarni tanlaydi.</p>
              </div>
            </aside>
          </div>
        )}
      </div>
    </Container>
  );
}
