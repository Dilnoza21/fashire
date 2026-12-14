import type { Metadata } from "next";
import { Archivo, Bodoni_Moda } from "next/font/google";
import { SiteHeader } from "@/components/site-header";
import "./globals.css";

const archivo = Archivo({ variable: "--font-archivo", subsets: ["latin", "latin-ext"], axes: ["wdth"], display: "swap" });
const bodoni = Bodoni_Moda({ variable: "--font-bodoni", subsets: ["latin", "latin-ext"], style: ["italic"], display: "swap" });

export const metadata: Metadata = {
  title: "Fashire — moda dizaynerlari uchun kafolatli platforma",
  description: "Buyurtmachi va moda dizaynerlari uchun escrow, AI dizayn brifi va tasdiqlangan portfolio.",
};

export default function RootLayout({ children }: Readonly<{ children: React.ReactNode }>) {
  return (
    <html lang="uz" className={`${archivo.variable} ${bodoni.variable}`}>
      <body className="min-h-screen bg-paper text-ink antialiased">
        <SiteHeader />
        <main>{children}</main>
        <footer className="relative mt-32 overflow-hidden border-t rule">
          <div aria-hidden className="satin absolute -right-[10%] -top-16 h-72 w-[60%] opacity-45" />
          <div className="relative mx-auto flex max-w-[1680px] items-end justify-between px-10 pb-10 pt-28">
            <span className="display wide text-[56px] leading-none">Fashire</span>
            <span className="flex gap-6 text-[13px] text-muted"><a href="/credits" className="link-underline">Rasmlar mualliflari</a><span>Toshkent · kafolatli moda frilans · 2026</span></span>
          </div>
        </footer>
      </body>
    </html>
  );
}
