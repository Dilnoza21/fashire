import Link from "next/link";

export default function NotFound() {
  return (
    <div className="mx-auto max-w-[1680px] px-10 py-32 text-center">
      <div className="eyebrow">404</div>
      <h1 className="display mt-4 text-6xl">Sahifa topilmadi</h1>
      <Link href="/" className="eyebrow link-underline mt-10 inline-block !text-ink">Bosh sahifaga →</Link>
    </div>
  );
}
