import type { Metadata } from "next";
import { Archivo, Bodoni_Moda, Playfair_Display, Roboto_Flex } from "next/font/google";
import { SiteHeader } from "@/components/site-header";
import { SiteFooter } from "@/components/site-footer";
import { I18nProvider } from "@/lib/i18n";
import "./globals.css";

const archivo = Archivo({ variable: "--font-archivo", subsets: ["latin", "latin-ext"], axes: ["wdth"], display: "swap" });
const bodoni = Bodoni_Moda({ variable: "--font-bodoni", subsets: ["latin", "latin-ext"], style: ["italic"], display: "swap" });
// Cyrillic fallbacks for Russian: same width axis for the expanded display, a Didone italic for the accent.
const flex = Roboto_Flex({ variable: "--font-flex", subsets: ["cyrillic"], axes: ["wdth"], display: "swap", preload: false });
const playfair = Playfair_Display({ variable: "--font-playfair", subsets: ["cyrillic"], style: ["italic"], display: "swap", preload: false });

export const metadata: Metadata = {
  title: "Fashire — moda dizaynerlari uchun kafolatli platforma",
  description: "Buyurtmachi va moda dizaynerlari uchun escrow, AI dizayn brifi va tasdiqlangan portfolio.",
};

export default function RootLayout({ children }: Readonly<{ children: React.ReactNode }>) {
  return (
    <html lang="uz" className={`${archivo.variable} ${bodoni.variable} ${flex.variable} ${playfair.variable}`}>
      <body className="min-h-screen bg-paper text-ink antialiased">
        <I18nProvider>
          <SiteHeader />
          <main>{children}</main>
          <SiteFooter />
        </I18nProvider>
      </body>
    </html>
  );
}
