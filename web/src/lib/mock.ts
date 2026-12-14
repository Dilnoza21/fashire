import type { Lang } from "./i18n";

/** Frontend-only demo data for Messages and Payment. Nothing here touches the API. */

type L = Record<Lang, string>;

export interface MockDeal {
  id: string; designer: string; initials: string; pro: boolean; city: string; brand: string; brandInitials: string;
  project: L; amount: number; status: "awaiting" | "funded" | "submitted"; image: string;
}

export interface MockMessage { id: string; from: "me" | "them"; text: L | string; at: number; attachment?: { name: string; image: string } }

export interface MockConversation { id: string; deal: MockDeal; with: { name: string; initials: string }; online: boolean; lastSeenMin: number; unread: number; messages: MockMessage[] }

export const DEALS: MockDeal[] = [
  { id: "d1", brand: "\"Ipak Yo'li\" tikuv fabrikasi", brandInitials: "IY", designer: "Nodira Yusupova", initials: "NY", pro: false, city: "Toshkent", amount: 4_500_000, status: "awaiting", image: "/images/cat-lekala.jpg",
    project: { uz: "Ayollar kuzgi paltosi: lekala va gradatsiya", ru: "Женское осеннее пальто: лекала и градация", en: "Women's autumn coat: pattern and grading" } },
  { id: "d2", brand: "Oq Saroy Bridal", brandInitials: "OS", designer: "Gulnora Saidova", initials: "GS", pro: true, city: "Samarqand", amount: 3_200_000, status: "funded", image: "/images/plate-dress.jpg",
    project: { uz: "Kelinlik ko'ylagi eskizlari", ru: "Эскизы свадебного платья", en: "Bridal gown sketches" } },
  { id: "d3", brand: "Bahor Moda", brandInitials: "BM", designer: "Dilfuza Karimova", initials: "DK", pro: false, city: "Buxoro", amount: 2_800_000, status: "submitted", image: "/images/swatches.jpg",
    project: { uz: "Atlas chopon kapsula kolleksiyasi", ru: "Капсула чапанов из атласа", en: "Ikat chapan capsule collection" } },
  { id: "d4", brand: "Navro'z Sport", brandInitials: "NS", designer: "Timur Abdullayev", initials: "TA", pro: true, city: "Toshkent", amount: 3_500_000, status: "awaiting", image: "/images/cat-3d.jpg",
    project: { uz: "Bomber kurtka 3D namunasi", ru: "3D-образец куртки-бомбера", en: "Bomber jacket 3D sample" } },
];

const min = (m: number) => Date.now() - m * 60_000;

export const commissionPct = (d: MockDeal) => (d.pro ? 5 : 10);

function baseConversations(): Omit<MockConversation, "with">[] {
  const [d1, d2, d3, d4] = DEALS;
  return [
    { id: "c1", deal: d1, online: true, lastSeenMin: 0, unread: 2, messages: [
      { id: "m1", from: "me", at: min(95), text: { uz: "Assalomu alaykum! Paltoning briefini ko'rdingizmi? 42–52 o'lchamlar, 50 dona.", ru: "Здравствуйте! Вы видели бриф по пальто? Размеры 42–52, партия 50 штук.", en: "Hello! Did you see the coat brief? Sizes 42–52, a batch of 50." } },
      { id: "m2", from: "them", at: min(90), text: { uz: "Va alaykum assalom! Ha, ko'rdim. Asosiy o'lcham 46 dan gradatsiya qilaman, astar va dublerin lekalalari ham bo'ladi.", ru: "Здравствуйте! Да, посмотрела. Сделаю градацию от базового 46, будут и лекала подклада и дублерина.", en: "Hi! Yes, I did. I'll grade from a base size 46, with lining and interfacing patterns too." } },
      { id: "m3", from: "them", at: min(88), text: { uz: "Shunga o'xshash ishim — portfolioda, tasdiqlangan.", ru: "Похожая работа есть в портфолио, подтверждённая.", en: "A similar job is in my portfolio, verified." }, attachment: { name: "palto-lekala-46.pdf", image: "/images/cat-lekala.jpg" } },
      { id: "m4", from: "me", at: min(30), text: { uz: "Zo'r. Muddat 14 kun bo'lsa ulgurasizmi?", ru: "Отлично. Успеете за 14 дней?", en: "Great. Can you make it in 14 days?" } },
      { id: "m5", from: "them", at: min(6), text: { uz: "Ha, 12 kunda topshiraman. Escrow'ga to'lov tushgach boshlayman.", ru: "Да, сдам за 12 дней. Начну, как только оплата поступит в эскроу.", en: "Yes, I'll deliver in 12 days. I'll start once the payment is in escrow." } },
      { id: "m6", from: "them", at: min(5), text: { uz: "To'lov tugmasi chatning o'ng tomonida.", ru: "Кнопка оплаты — справа от чата.", en: "The payment button is to the right of the chat." } },
    ] },
    { id: "c2", deal: d2, online: false, lastSeenMin: 42, unread: 0, messages: [
      { id: "m1", from: "them", at: min(1500), text: { uz: "Uchta siluet variantini tayyorladim: A-siluet, korset + fatin, va yengil ampir.", ru: "Подготовила три варианта силуэта: А-силуэт, корсет + фатин и лёгкий ампир.", en: "I've prepared three silhouettes: A-line, corset with tulle, and a light empire line." }, attachment: { name: "kelinlik-eskiz-v1.jpg", image: "/images/plate-dress.jpg" } },
      { id: "m2", from: "me", at: min(1440), text: { uz: "Ikkinchisi yoqdi. Gipyur yengni qo'shsak bo'ladimi?", ru: "Нравится второй. Можно добавить рукава из гипюра?", en: "I like the second one. Could we add guipure sleeves?" } },
      { id: "m3", from: "them", at: min(60), text: { uz: "Albatta, ertaga yangilangan eskizni yuboraman.", ru: "Конечно, завтра пришлю обновлённый эскиз.", en: "Of course, I'll send the updated sketch tomorrow." } },
    ] },
    { id: "c3", deal: d3, online: true, lastSeenMin: 0, unread: 1, messages: [
      { id: "m1", from: "them", at: min(300), text: { uz: "Kapsula tayyor: 5 ta chopon, adras va ipak. Preview suv belgisi bilan yuklandi.", ru: "Капсула готова: 5 чапанов, адрас и шёлк. Превью загружено с водяным знаком.", en: "The capsule is ready: 5 chapans in adras and silk. The preview is uploaded with a watermark." }, attachment: { name: "chopon-preview.jpg", image: "/images/swatches.jpg" } },
      { id: "m2", from: "them", at: min(12), text: { uz: "Ko'rib chiqib, tasdiqlasangiz asl fayllar ochiladi.", ru: "Посмотрите и подтвердите — тогда откроются исходники.", en: "Review and approve, and the original files unlock." } },
    ] },
    { id: "c4", deal: d4, online: false, lastSeenMin: 180, unread: 0, messages: [
      { id: "m1", from: "me", at: min(2900), text: { uz: "CLO3D'da mato fizikasi bilan 4 ta render kerak.", ru: "Нужно 4 рендера в CLO3D с физикой ткани.", en: "I need 4 renders in CLO3D with fabric physics." } },
      { id: "m2", from: "them", at: min(2880), text: { uz: "Tushunarli. Kurtka uchun neylon va trikotaj manjet sozlamalarini tayyorlab qo'yaman.", ru: "Понял. Подготовлю настройки нейлона и трикотажных манжет.", en: "Got it. I'll prepare nylon and rib-knit cuff settings." } },
    ] },
  ];
}

/**
 * The same four deals seen from either side: a brand talks to designers; a designer talks to brands
 * (messages flip sides, so "me" is always the person signed in).
 */
export function initialConversations(role: "Client" | "Designer"): MockConversation[] {
  return baseConversations().map(c => role === "Client"
    ? { ...c, with: { name: c.deal.designer, initials: c.deal.initials } }
    : flipped({ ...c, with: { name: c.deal.brand, initials: c.deal.brandInitials } }));
}

function flipped(c: MockConversation): MockConversation {
  const messages = c.messages.map(m => ({ ...m, from: m.from === "me" ? "them" as const : "me" as const }));
  let unread = 0;
  for (let i = messages.length - 1; i >= 0 && messages[i].from === "them"; i--) unread++;
  return { ...c, messages, unread };
}

export const AUTO_REPLIES: L[] = [
  { uz: "Qabul qildim, rahmat! Bugun kechgacha javob beraman.", ru: "Принято, спасибо! Отвечу сегодня до вечера.", en: "Got it, thanks! I'll reply by this evening." },
  { uz: "Yaxshi fikr. Eskizga qo'shib, preview yuboraman.", ru: "Хорошая идея. Добавлю в эскиз и пришлю превью.", en: "Good idea. I'll add it to the sketch and send a preview." },
  { uz: "Kelishdik. Barcha tafsilotlar shu chatda qolsin.", ru: "Договорились. Пусть все детали остаются в этом чате.", en: "Agreed. Let's keep all the details in this chat." },
];

/** Mirrors the platform's Anti-Leak rule on the client, for the demo. */
export const leaks = (s: string) =>
  /(\+?998[\s-]?\d{2}|\b9[0-9][\s-]?\d{3}[\s-]?\d{2}[\s-]?\d{2}\b|@[a-z0-9_]{3,}|t\.me|https?:\/\/|www\.|\b(8600|9860|5614|4\d{3})[\s-]?\d{4}[\s-]?\d{4}[\s-]?\d{4}\b)/i.test(s);

export const SERVICES = { top: 29_000, pro: 49_000, boost: 25_000 } as const;
export const MOCK_BALANCE = 1_250_000;
