/**
 * Formatting helpers. They follow the interface language: I18nProvider calls setFormatLang() while it renders,
 * so every component below it formats in the chosen language without passing it around.
 */
type Lang = "uz" | "ru" | "en";
let LANG: Lang = "uz";
export const setFormatLang = (l: Lang) => { LANG = l; };

const CURRENCY: Record<Lang, string> = { uz: "so'm", ru: "сум", en: "UZS" };
const group = (n: number) => Math.round(n).toLocaleString("ru-RU").replace(/\s|,/g, " ");
export const som = (n: number | null | undefined) => (n == null ? "—" : `${group(n)} ${CURRENCY[LANG]}`);
/** The number without the currency, for ranges such as "1 200 000 – 1 800 000 so'm". */
export const amount = (n: number | null | undefined) => (n == null ? "—" : group(n));

const MONTHS: Record<Lang, string[]> = {
  uz: ["yanvar", "fevral", "mart", "aprel", "may", "iyun", "iyul", "avgust", "sentabr", "oktabr", "noyabr", "dekabr"],
  ru: ["января", "февраля", "марта", "апреля", "мая", "июня", "июля", "августа", "сентября", "октября", "ноября", "декабря"],
  en: ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"],
};

export const shortDate = (iso: string | null | undefined) => {
  if (!iso) return "—";
  const d = new Date(iso);
  const m = MONTHS[LANG][d.getMonth()];
  return LANG === "uz" ? `${d.getDate()}-${m}, ${d.getFullYear()}` : LANG === "ru" ? `${d.getDate()} ${m} ${d.getFullYear()}` : `${d.getDate()} ${m} ${d.getFullYear()}`;
};

const pad = (n: number) => String(n).padStart(2, "0");
export const time = (iso: string) => { const d = new Date(iso); return `${pad(d.getHours())}:${pad(d.getMinutes())}`; };
export const dateTime = (iso: string | null | undefined) => (iso ? `${shortDate(iso)} · ${time(iso)}` : "—");

export const tag = (t: string) => t.replace(/^#/, "");

const WORK_LABELS: Record<Lang, Record<string, string>> = {
  uz: { eskiz: "Eskiz", lekala: "Lekala", gradatsiya: "Gradatsiya", "tech-pack": "Tech pack", "3d-model": "3D model", "namuna-tikish": "Namuna tikish", "texnologik-karta": "Texnologik karta", "tayyor-mahsulot": "Tayyor mahsulot" },
  ru: { eskiz: "Эскиз", lekala: "Лекала", gradatsiya: "Градация", "tech-pack": "Тех. пакет", "3d-model": "3D-модель", "namuna-tikish": "Пошив образца", "texnologik-karta": "Технологическая карта", "tayyor-mahsulot": "Готовое изделие" },
  en: { eskiz: "Sketch", lekala: "Pattern", gradatsiya: "Grading", "tech-pack": "Tech pack", "3d-model": "3D model", "namuna-tikish": "Sample sewing", "texnologik-karta": "Spec sheet", "tayyor-mahsulot": "Finished garment" },
};
export const workLabel = (w: string) => WORK_LABELS[LANG][w] ?? w;

export const capitalize = (s: string | null | undefined) => (s ? s[0].toUpperCase() + s.slice(1) : "—");

const BLOCK_REASONS: Record<Lang, Record<string, string>> = {
  uz: { phone: "telefon raqam", card: "karta raqami", username: "Telegram/Instagram", telegram: "Telegram havolasi", link: "havola", email: "elektron pochta", messenger: "messenjer manzili", spelled_phone: "so'z bilan yozilgan raqam" },
  ru: { phone: "номер телефона", card: "номер карты", username: "Telegram/Instagram", telegram: "ссылка Telegram", link: "ссылка", email: "e-mail", messenger: "мессенджер", spelled_phone: "номер словами" },
  en: { phone: "phone number", card: "card number", username: "Telegram/Instagram", telegram: "Telegram link", link: "link", email: "email", messenger: "messenger handle", spelled_phone: "spelled-out number" },
};
const CONTACT: Record<Lang, string> = { uz: "kontakt ma'lumoti", ru: "контактные данные", en: "contact details" };
export const blockReason = (r: string | null) => (r ? BLOCK_REASONS[LANG][r] ?? r : CONTACT[LANG]);
