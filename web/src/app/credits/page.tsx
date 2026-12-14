import credits from "@/lib/image-credits.json";
import { Container } from "@/components/ui";

export const metadata = { title: "Rasmlar mualliflari — Fashire" };

type Credit = { file: string; title: string; creator: string; license: string; licenseUrl: string; source: string; provider: string; work?: string };

function Table({ items, folder }: { items: Credit[]; folder: string }) {
  return (
    <ul className="mt-8 grid grid-cols-2 gap-4">
      {items.map(c => (
        <li key={c.file} className="flex gap-4 rounded-[20px] border rule bg-white/60 p-4">
          <img src={`${folder}${c.file}`} alt="" loading="lazy" className="h-24 w-20 shrink-0 rounded-xl object-cover" />
          <div className="min-w-0 text-[14px]">
            <div className="truncate font-medium">{c.work ?? c.title}</div>
            <div className="mt-1 truncate text-muted">&ldquo;{c.title}&rdquo; — {c.creator || "noma'lum muallif"}</div>
            <div className="mt-2 flex flex-wrap gap-x-4 gap-y-1">
              <a href={c.licenseUrl} target="_blank" rel="noreferrer" className="link-underline">{c.license}</a>
              <a href={c.source} target="_blank" rel="noreferrer" className="link-underline">Manba ({c.provider})</a>
            </div>
          </div>
        </li>
      ))}
    </ul>
  );
}

export default function CreditsPage() {
  return (
    <Container className="py-16">
      <h1 className="display text-[72px]">Rasmlar mualliflari</h1>
      <p className="mt-5 max-w-[64ch] text-[16px] leading-relaxed text-ink-soft">
        Saytdagi fotosuratlar va arxiv eskizlari ochiq litsenziyali (CC0, Public Domain, CC BY, CC BY-SA) manbalardan Openverse orqali olingan,
        kesilgan va kulrang tonda ko&apos;rsatiladi. Demo dizaynerlarning portfolio rasmlari ham shular — ular haqiqiy mualliflarning ishi emas.
      </p>
      <h2 className="display mt-14 text-[36px]">Sayt rasmlari</h2>
      <Table items={credits.editorial as Credit[]} folder="/images/" />
      <h2 className="display mt-14 text-[36px]">Demo portfolio</h2>
      <p className="mt-3 text-[15px] text-muted">Seed ma&apos;lumotlaridagi ishlar uchun; rasm fayllari backend/src/Host.Api/Seed/photos da.</p>
      <ul className="mt-6 space-y-2 text-[14px]">
        {(credits.portfolio as Credit[]).map(c => (
          <li key={c.file} className="flex flex-wrap gap-x-3">
            <span className="font-medium">{c.work}</span><span className="text-muted">— &ldquo;{c.title}&rdquo;, {c.creator || "noma'lum muallif"}</span>
            <a href={c.licenseUrl} target="_blank" rel="noreferrer" className="link-underline">{c.license}</a>
            <a href={c.source} target="_blank" rel="noreferrer" className="link-underline">manba</a>
          </li>
        ))}
      </ul>
    </Container>
  );
}
