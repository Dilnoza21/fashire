export const som = (n: number | null | undefined) =>
  n == null ? "—" : `${Math.round(n).toLocaleString("ru-RU").replace(/ | |,/g, " ")} so'm`;

const MONTHS = ["yanvar", "fevral", "mart", "aprel", "may", "iyun", "iyul", "avgust", "sentabr", "oktabr", "noyabr", "dekabr"];

export const shortDate = (iso: string | null | undefined) => {
  if (!iso) return "—";
  const d = new Date(iso);
  return `${d.getDate()}-${MONTHS[d.getMonth()]}, ${d.getFullYear()}`;
};

const pad = (n: number) => String(n).padStart(2, "0");
export const time = (iso: string) => { const d = new Date(iso); return `${pad(d.getHours())}:${pad(d.getMinutes())}`; };
export const dateTime = (iso: string | null | undefined) => (iso ? `${shortDate(iso)} · ${time(iso)}` : "—");

export const tag = (t: string) => t.replace(/^#/, "");

const WORK_LABELS: Record<string, string> = {
  eskiz: "Eskiz", lekala: "Lekala", gradatsiya: "Gradatsiya", "tech-pack": "Tech pack", "3d-model": "3D model",
  "namuna-tikish": "Namuna tikish", "texnologik-karta": "Texnologik karta",
};
export const workLabel = (w: string) => WORK_LABELS[w] ?? w;

export const capitalize = (s: string | null | undefined) => (s ? s[0].toUpperCase() + s.slice(1) : "—");

const BLOCK_REASONS: Record<string, string> = {
  phone: "telefon raqam", card: "karta raqami", username: "Telegram/Instagram", telegram: "Telegram havolasi",
  link: "havola", email: "elektron pochta", messenger: "messenjer manzili", spelled_phone: "so'z bilan yozilgan raqam",
};
export const blockReason = (r: string | null) => (r ? BLOCK_REASONS[r] ?? r : "kontakt ma'lumoti");
