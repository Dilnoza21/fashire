"use client";

import Link from "next/link";
import { usePT, useT } from "@/lib/i18n";

export default function NotFound() {
  const t = usePT().errors;
  const home = useT().common.toHome;
  return (
    <div className="mx-auto max-w-[1680px] px-10 py-32 text-center">
      <div className="eyebrow">404</div>
      <h1 className="display mt-4 text-6xl">{t.notFound}</h1>
      <Link href="/" className="eyebrow link-underline mt-10 inline-block !text-ink">{home} →</Link>
    </div>
  );
}
