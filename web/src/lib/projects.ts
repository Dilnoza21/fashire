import { api } from "./api";
import type { DesignerCard, DesignerProfile, PortfolioItem } from "./types";

/** A project = one portfolio work, carried with the designer who made it. */
export interface Project { work: PortfolioItem; designer: Pick<DesignerProfile, "id" | "fullName" | "specialization" | "city" | "isPro" | "rating" | "ratingCount"> }

export const WORK_FILTERS = [
  { key: "all", label: "Barchasi" },
  { key: "top", label: "Top loyihalar" },
  { key: "lekala", label: "Lekala" },
  { key: "eskiz", label: "Eskiz" },
  { key: "3d", label: "3D" },
  { key: "tech", label: "Tech pack" },
] as const;
export type WorkFilter = (typeof WORK_FILTERS)[number]["key"];

const has = (p: Project, ...keys: string[]) => {
  const bag = [...p.work.aiTags, p.work.style?.workType ?? ""].join(" ").toLowerCase();
  return keys.some(k => bag.includes(k));
};

export function matchesFilter(p: Project, f: WorkFilter): boolean {
  switch (f) {
    case "all": return true;
    case "top": return p.work.isVerifiedWork;
    case "lekala": return has(p, "lekala", "gradatsiya", "konstruktor");
    case "eskiz": return has(p, "eskiz");
    case "3d": return has(p, "3d");
    case "tech": return has(p, "tech", "texnologik");
  }
}

/** Verified works first, then by the designer's rating, then newest. */
export const rankProjects = (xs: Project[]) => [...xs].sort((a, b) =>
  Number(b.work.isVerifiedWork) - Number(a.work.isVerifiedWork) ||
  b.designer.rating - a.designer.rating ||
  +new Date(b.work.createdAt) - +new Date(a.work.createdAt));

/** Designers and all their portfolio works (the API exposes works per designer). */
export async function loadCatalog(): Promise<{ designers: DesignerCard[]; projects: Project[] }> {
  const designers = await api<DesignerCard[]>("/api/designers?pageSize=50", { token: null });
  const profiles = await Promise.all(designers.map(c => api<DesignerProfile>(`/api/designers/${c.id}`, { token: null }).catch(() => null)));
  const projects = rankProjects(profiles.filter((p): p is DesignerProfile => !!p).flatMap(d =>
    d.portfolio.map(work => ({ work, designer: { id: d.id, fullName: d.fullName, specialization: d.specialization, city: d.city, isPro: d.isPro, rating: d.rating, ratingCount: d.ratingCount } }))));
  return { designers, projects };
}

export const loadProjects = () => loadCatalog().then(c => c.projects);
