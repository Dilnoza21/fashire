import type { Metadata } from "next";
import { Inter, Playfair_Display } from "next/font/google";
import { SiteHeader } from "@/components/site-header";
import "./globals.css";

const serif = Playfair_Display({ variable: "--font-playfair", subsets: ["latin", "latin-ext", "cyrillic"], display: "swap" });
const sans = Inter({ variable: "--font-inter", subsets: ["latin", "latin-ext", "cyrillic"], display: "swap" });

export const metadata: Metadata = {
  title: "Fashire — moda dizaynerlari uchun kafolatli platforma",
  description: "Buyurtmachi va moda dizaynerlari uchun escrow, AI tech pack va tasdiqlangan portfolio.",
};

export default function RootLayout({ children }: Readonly<{ children: React.ReactNode }>) {
  return (
    <html lang="uz" className={`${serif.variable} ${sans.variable}`}>
      <body className="min-h-screen bg-paper text-ink antialiased">
        <SiteHeader />
        <main>{children}</main>
        <footer className="mt-32 border-t rule">
          <div className="mx-auto flex max-w-[1680px] items-center justify-between px-10 py-8">
            <span className="display text-xl">Fashire</span>
            <span className="eyebrow">Toshkent · Kafolatli moda frilans · 2026</span>
          </div>
        </footer>
      </body>
    </html>
  );
}
