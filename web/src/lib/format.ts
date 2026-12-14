export const som = (n: number | null | undefined) =>
  n == null ? "—" : `${Math.round(n).toLocaleString("ru-RU").replace(/ | |,/g, " ")} so'm`;

export const shortDate = (iso: string | null | undefined) =>
  iso ? new Date(iso).toLocaleDateString("uz-UZ", { day: "numeric", month: "long", year: "numeric" }) : "—";

export const time = (iso: string) => new Date(iso).toLocaleTimeString("uz-UZ", { hour: "2-digit", minute: "2-digit" });

export const tag = (t: string) => t.replace(/^#/, "");

const WORK_LABELS: Record<string, string> = {
  eskiz: "Eskiz", lekala: "Lekala", gradatsiya: "Gradatsiya", "tech-pack": "Tech pack", "3d-model": "3D model",
  "namuna-tikish": "Namuna tikish", "texnologik-karta": "Texnologik karta",
};
export const workLabel = (w: string) => WORK_LABELS[w] ?? w;

export const capitalize = (s: string | null | undefined) => (s ? s[0].toUpperCase() + s.slice(1) : "—");
