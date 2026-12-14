"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { api } from "@/lib/api";
import { useSession } from "@/lib/session";
import type { DesignerCard } from "@/lib/types";
import { Container, Eyebrow, ProMark } from "@/components/ui";

export default function Home() {
  const session = useSession();
  const [designers, setDesigners] = useState<DesignerCard[]>([]);
  useEffect(() => { api<DesignerCard[]>("/api/designers?pageSize=12", { token: null }).then(setDesigners).catch(() => setDesigners([])); }, []);
  const cta = session?.user.role === "Designer" ? "/client" : session ? "/client/new" : "/login?next=/client/new";
  const featured = designers.filter(d => d.coverImageUrl).slice(0, 4);

  return (
    <>
      <Container className="grid min-h-[calc(100vh-200px)] grid-cols-12 items-end gap-12 pb-20 pt-16">
        <div className="col-span-8 stagger">
          <Eyebrow>Moda dizaynerlari va buyurtmachilar uchun · Toshkent</Eyebrow>
          <h1 className="display mt-8 text-[clamp(72px,7.4vw,132px)] leading-[0.92] tracking-[-0.03em]">
            Lekaladan<br />kolleksiyagacha&nbsp;—<br /><em className="text-accent">kafolat bilan.</em>
          </h1>
        </div>
        <div className="col-span-4 col-start-9 animate-rise pb-4 pl-8 [animation-delay:400ms]">
          <p className="text-[17px] leading-relaxed text-ink-soft">
            Bir gap yozing — AI uni tech packka aylantiradi va haqiqiy ishlari bilan isbotlangan dizaynerlarni topadi.
            Pul escrow&apos;da turadi va faqat siz ishni tasdiqlaganingizda o&apos;tadi.
          </p>
          <Link href={cta} className="group mt-10 flex h-16 items-center justify-between bg-ink px-8 text-[12px] font-medium uppercase tracking-[0.22em] text-paper transition-colors duration-300 hover:bg-accent">
            Buyurtma berish <span className="text-lg transition-transform duration-300 group-hover:translate-x-1">→</span>
          </Link>
        </div>
      </Container>

      <section className="border-y border-ink">
        <Container className="grid grid-cols-4 divide-x divide-line">
          {[["01", "AI tech pack", "Oddiy matndan kiyim turi, siluet, o'lchamlar, narx va aniqlashtirish kerak bo'lgan bandlar."],
            ["02", "Isbotlangan moslik", "Dizaynerlar reklamaga emas, aynan shu ish bo'yicha tasdiqlangan portfoliosiga qarab tanlanadi."],
            ["03", "Escrow va suv belgisi", "Pul muzlatiladi, ish suv belgisi bilan topshiriladi, nusxa ko'chirish avtomatik tekshiriladi."],
            ["04", "Anti-Leak chat", "Kontaktlar bloklanadi — kelishuv va to'lov platforma ichida himoyalangan holda qoladi."]].map(([n, t, d]) => (
            <div key={n} className="px-8 py-12 first:pl-0">
              <div className="display text-[15px] text-accent">{n}</div>
              <h3 className="display mt-4 text-[28px]">{t}</h3>
              <p className="mt-3 text-[14px] leading-relaxed text-ink-soft">{d}</p>
            </div>
          ))}
        </Container>
      </section>

      {featured.length > 0 && (
        <Container className="pt-24">
          <div className="flex items-end justify-between border-b border-ink pb-6">
            <h2 className="display text-[56px]">Dizaynerlar</h2>
            <Eyebrow>Portfolio · tasdiqlangan ishlar</Eyebrow>
          </div>
          <div className="stagger mt-12 grid grid-cols-4 gap-10">
            {featured.map(d => (
              <Link key={d.id} href={`/designers/${d.id}`} className="group">
                <div className="overflow-hidden bg-paper-deep">
                  <img src={d.coverImageUrl!} alt={d.fullName} className="work-img aspect-[3/4] w-full object-cover group-hover:scale-[1.03]" />
                </div>
                <div className="mt-5 flex items-center gap-3"><h3 className="display text-[26px]">{d.fullName}</h3>{d.isPro && <ProMark />}</div>
                <p className="mt-1 text-[13px] text-muted">{d.specialization}</p>
                <p className="eyebrow mt-3 !text-[10px]">{d.verifiedWorksCount} tasdiqlangan ish · {d.city}</p>
              </Link>
            ))}
          </div>
        </Container>
      )}
    </>
  );
}
