"use client";

import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from "react";
import { dictionaries, type Dict } from "./dictionaries";
import { pages, type PagesDict } from "./dict-pages";
import { setFormatLang } from "./format";

export type Lang = "uz" | "ru" | "en";
export const LANGS: { code: Lang; native: string }[] = [
  { code: "uz", native: "O'zbekcha" },
  { code: "ru", native: "Русский" },
  { code: "en", native: "English" },
];
const KEY = "fashire.lang";
const LOCALE: Record<Lang, string> = { uz: "uz-UZ", ru: "ru-RU", en: "en-GB" };

const Ctx = createContext<{ lang: Lang; setLang: (l: Lang) => void }>({ lang: "uz", setLang: () => {} });

export function I18nProvider({ children }: { children: ReactNode }) {
  const [lang, setLangState] = useState<Lang>("uz");
  setFormatLang(lang); // before children render, so som()/shortDate() follow the language on this pass
  useEffect(() => {
    const saved = localStorage.getItem(KEY) as Lang | null;
    if (saved && saved in dictionaries) setLangState(saved);
  }, []);
  useEffect(() => { document.documentElement.lang = lang; }, [lang]);
  const setLang = useCallback((l: Lang) => { setLangState(l); localStorage.setItem(KEY, l); }, []);
  const value = useMemo(() => ({ lang, setLang }), [lang, setLang]);
  return <Ctx.Provider value={value}>{children}</Ctx.Provider>;
}

export const useLang = () => useContext(Ctx);
export function useT(): Dict { return dictionaries[useContext(Ctx).lang]; }
/** Copy for the deal flow screens (cabinet, order, contract, chat, designer profile). */
export function usePT(): PagesDict { return pages[useContext(Ctx).lang]; }

const CURRENCY: Record<Lang, string> = { uz: "so'm", ru: "сум", en: "UZS" };
/** Money in the current language: 4 500 000 so'm / 4 500 000 сум / 4 500 000 UZS. */
export const money = (n: number | null | undefined, lang: Lang) =>
  n == null ? "—" : `${Math.round(n).toLocaleString("ru-RU").replace(/\s|,/g, " ")} ${CURRENCY[lang]}`;
export const clock = (d: Date, lang: Lang) => d.toLocaleTimeString(LOCALE[lang], { hour: "2-digit", minute: "2-digit", hour12: false });
export const day = (d: Date, lang: Lang) => d.toLocaleDateString(LOCALE[lang], { day: "numeric", month: "long" });
