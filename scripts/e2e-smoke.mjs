#!/usr/bin/env node
// End-to-end smoke test for the Fashire backend (Node 18+).
//   cd scripts && npm install && node e2e-smoke.mjs [baseUrl]
// Requires the API running in Development mode (demo login enabled) with fresh or seeded data.
//
// Happy path: order (+Top boost) → proposals (PRO first) → Anti-Leak block → escrow fund → watermarked submit
//             → approve (5% PRO commission, balance, Verified Work) → presigned original.
// Dispute path: second contract → dispute → admin refunds client.
// Also: refresh-token rotation, 7/14-day ads, background jobs (AI tags, watermark), ratings, a real SignalR client
// (chat latency < 1 s, ContractUpdated events, presence) and average REST latency (< 300 ms).

import * as signalR from "@microsoft/signalr";

const args = process.argv.slice(2);
const DEMO_ONLY = args.includes("--demo");
const BASE = (args.find(a => !a.startsWith("--")) ?? process.env.API_URL ?? "http://localhost:5000").replace(/\/$/, "");
let passed = 0;

function ok(cond, msg) {
  if (!cond) { console.error(`  ✗ ${msg}`); process.exit(1); }
  passed++; console.log(`  ✓ ${msg}`);
}

async function call(method, path, { token, body, form, expect } = {}) {
  const headers = {};
  if (token) headers.Authorization = `Bearer ${token}`;
  let payload;
  if (form) payload = form;
  else if (body !== undefined) { headers["Content-Type"] = "application/json"; payload = JSON.stringify(body); }
  const res = await fetch(BASE + path, { method, headers, body: payload });
  const text = await res.text();
  const data = text ? JSON.parse(text) : null;
  const okStatus = expect ? res.status === expect : res.ok;
  if (!okStatus) {
    console.error(`  ✗ ${method} ${path} → ${res.status}`, data);
    process.exit(1);
  }
  return data;
}

const sleep = ms => new Promise(r => setTimeout(r, ms));
async function waitFor(fn, what, timeoutMs = 15000) {
  const start = Date.now();
  for (;;) {
    const v = await fn();
    if (v) return v;
    if (Date.now() - start > timeoutMs) { console.error(`  ✗ timed out waiting for ${what}`); process.exit(1); }
    await sleep(250);
  }
}

function connectHub(token) {
  const conn = new signalR.HubConnectionBuilder()
    .withUrl(`${BASE}/hubs/chat`, { accessTokenFactory: () => token })
    .configureLogging(signalR.LogLevel.Warning).build();
  const events = [];
  const waiters = [];
  for (const name of ["ReceiveMessage", "MessageSent", "MessageBlocked", "ContractUpdated", "PortfolioItemUpdated", "PaymentCompleted"]) {
    conn.on(name, payload => {
      const e = { name, payload, at: performance.now() };
      events.push(e);
      for (const w of [...waiters]) if (w.match(e)) { waiters.splice(waiters.indexOf(w), 1); w.resolve(e); }
    });
  }
  conn.next = (match, what, timeoutMs = 10000) => {
    const found = events.find(match);
    if (found) { events.splice(events.indexOf(found), 1); return Promise.resolve(found); }
    return new Promise((resolve, reject) => {
      const w = { match: e => { if (match(e)) { events.splice(events.indexOf(e), 1); return true; } return false; }, resolve };
      waiters.push(w);
      setTimeout(() => reject(new Error(`no SignalR event: ${what}`)), timeoutMs);
    });
  };
  return conn;
}

const login = async (role, phone) => (await call("POST", "/api/auth/demo-login", { body: { role, phone } })).accessToken;

// 64×64 PNG used as the designer's "finished work".
const PNG = Buffer.from(
  "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAIAAAAlC+aJAAAAT0lEQVR42u3PQQkAAAgEsAtmCGMbywi+hcEKLFP9WgQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQELgu8Q0E84j5RcwAAAABJRU5ErkJggg==",
  "base64");
const imageForm = () => { const f = new FormData(); f.append("file", new Blob([PNG], { type: "image/png" }), "final-lekala.png"); return f; };

// ---------------------------------------------------------------------------------------------------------------
// Hackathon demo (≈60 s on stage): client writes one sentence → AI tech pack → order → AI picks the 3 best designers.
//   node e2e-smoke.mjs --demo        (only this part)
// ---------------------------------------------------------------------------------------------------------------
const DEMO_TEXT = "Ayollar uchun kuzgi palto, oversize siluet, 42–52 o'lchamlar, 50 dona partiya. Lekala va gradatsiya kerak, texnologik karta bilan.";
const som = n => n == null ? "—" : `${Number(n).toLocaleString("ru-RU").replace(/\u00a0/g, " ")} so'm`;
const bar = n => "█".repeat(Math.round(n / 10)).padEnd(10, "░");

async function demo() {
  console.log("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
  console.log(" FASHIRE · AI demo: matndan tech pack va eng mos dizaynerlar");
  console.log("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n");
  const client = await login("Client", "+998900000004");
  console.log(`1) Buyurtmachi yozadi:\n   "${DEMO_TEXT}"\n`);

  const tz = await call("POST", "/api/orders/generate-tz", { token: client, body: { text: DEMO_TEXT } });
  const tp = tz.techPack;
  console.log(`2) AI tech pack qoralamasi (${tz.source}):`);
  console.log(`   Kiyim:        ${tp.garmentType ?? "—"} · ${tp.targetGroup ?? "—"} · siluet: ${tp.silhouette ?? "—"}`);
  console.log(`   O'lchamlar:   ${tp.sizeRange ?? "—"} · partiya: ${tp.quantity ?? "—"} dona`);
  console.log(`   Kerakli ish:  ${tp.requiredWork.join(", ")}`);
  console.log(`   Murakkablik:  ${tp.complexity} — ${tp.complexityReason}`);
  console.log(`   Narx taxmini: ${som(tp.estimatedPriceUzsMin)} – ${som(tp.estimatedPriceUzsMax)}`);
  console.log(`   Aniqlashtirish kerak: ${tp.missingInfo.slice(0, 4).join("; ")}\n`);
  ok(tp.garmentType && tp.requiredWork.includes("lekala") && tp.sizeRange && tp.quantity === 50, "tech pack: garment, required work, sizes, quantity");
  ok(tp.missingInfo.length > 0, "AI lists what the designer must clarify instead of inventing it");

  const created = await call("POST", "/api/orders", { token: client, expect: 201, body: {
    title: "Ayollar kuzgi paltosi: lekala va gradatsiya", rawDescription: DEMO_TEXT,
    budgetAmount: tp.estimatedPriceUzsMax ?? 4000000, deadlineDays: 14, structuredTz: tz, makeUrgentTop: false } });
  console.log(`3) Buyurtma yaratildi: ${created.order.title} (${som(created.order.budgetAmount)})\n`);

  const t = performance.now();
  const matches = await call("GET", `/api/orders/${created.order.id}/matches`, { token: client });
  console.log(`4) AI eng mos 3 dizaynerni tanladi (${(performance.now() - t).toFixed(0)} ms, ${matches[0]?.source}):`);
  matches.forEach((m, i) => {
    console.log(`\n   ${i + 1}. ${m.fullName}${m.isPro ? " ★PRO" : ""}   ${bar(m.matchScore)} ${m.matchScore}/100`);
    console.log(`      ${m.reason}`);
    console.log(`      Mos ko'nikmalar: ${m.matchedSkills.join(", ")} · ${m.topWorkImageUrls.length} ta ish rasmi`);
  });
  console.log("");
  ok(matches.length === 3 && matches.every(m => m.reason && m.matchScore > 0), "3 matches with score and reason");
  if (matches[0].source === "keyword-fallback")
    ok(matches[0].fullName === "Nodira Yusupova", "outerwear pattern maker (Nodira Yusupova) is #1 for the coat order");
  else
    ok(matches.some(m => m.fullName === "Nodira Yusupova"), "outerwear pattern maker (Nodira Yusupova) is in the AI top 3");
  await call("GET", `/api/orders/${created.order.id}/matches`, { token: await login("Designer", "+998900000002"), expect: 403 });
  ok(true, "matches are visible only to the order owner and admins");

  const profile = await call("GET", `/api/designers/${matches[0].designerId}`);
  console.log(`5) ${profile.fullName} uslub xulosasi: ${profile.style.topStyleKeywords.join(", ")} | ` +
    `kiyimlar: ${profile.style.topGarmentTypes.join(", ")} | texnikalar: ${profile.style.topTechniques.join(", ")}\n`);
  ok(profile.style.analyzedWorks > 0 && profile.style.topGarmentTypes.length > 0, "designer profile has an AI style summary");
  return { client, profile };
}

if (DEMO_ONLY) {
  await demo();
  console.log(`Demo OK (${passed} checks) ✔`);
  process.exit(0);
}

console.log(`Fashire E2E smoke test → ${BASE}\n`);
console.log("0. Hackathon demo: AI tech pack → order → AI designer matching");
const demoResult = await demo();

console.log("1. Auth (demo login + OTP)");
const rnd = String(Math.floor(1000000 + Math.random() * 8999999));
const otp = await call("POST", "/api/auth/send-otp", { body: { phone: `+998 91 ${rnd}` } });
ok(otp.sandbox === true, "send-otp works in sandbox mode");
const newUser = await call("POST", "/api/auth/verify-otp", { body: { phone: `91${rnd}`, code: "12345", role: "Client", fullName: "E2E Mijoz" } });
ok(newUser.accessToken && newUser.user.role === "Client", "verify-otp 12345 registers a new client");
const refreshed = await call("POST", "/api/auth/refresh", { body: { refreshToken: newUser.refreshToken } });
ok(refreshed.accessToken && refreshed.refreshToken !== newUser.refreshToken, "refresh token returns a new token pair (rotation)");
await call("POST", "/api/auth/refresh", { body: { refreshToken: newUser.refreshToken }, expect: 403 });
ok(true, "a used refresh token is rejected");
await call("POST", "/api/auth/logout", { body: { refreshToken: refreshed.refreshToken } });
await call("POST", "/api/auth/refresh", { body: { refreshToken: refreshed.refreshToken }, expect: 403 });
ok(true, "logout revokes the refresh token");
const client = await login("Client", "+998900000004");
const pro = await login("Designer", "+998900000002");
// Fresh non-PRO designer per run (the free plan allows only 5 proposals a month).
const rnd2 = String(Math.floor(1000000 + Math.random() * 8999999));
const designer = (await call("POST", "/api/auth/verify-otp", { body: { phone: `93${rnd2}`, code: "12345", role: "Designer", fullName: "E2E Dizayner" } })).accessToken;
const admin = await login("Admin", "+998900000001");
const proMe = await call("GET", "/api/auth/me", { token: pro });
ok(proMe.designer.isPro === true, "seeded designer #2 is PRO");
const before = { balance: proMe.designer.availableBalance, completed: proMe.designer.completedOrdersCount, ratings: proMe.designer.ratingCount };
const clientMe = await call("GET", "/api/auth/me", { token: client });

console.log("1b. SignalR + presence");
const clientHub = connectHub(client), proHub = connectHub(pro);
await Promise.all([clientHub.start(), proHub.start()]);
const presence = await call("GET", `/api/chat/presence?userIds=${proMe.id},${newUser.user.id}`, { token: client });
ok(presence[proMe.id] === true && presence[newUser.user.id] === false, "presence (Redis): connected designer online, other user offline");

console.log("2. AI TZ + order with SHOSHILINCH/Top (29 000 so'm)");
const tz = await call("POST", "/api/orders/generate-tz", { token: client,
  body: { text: "Erkaklar kostyumi uchun lekala va eskiz kerak, 48-56 o'lchamlar. 10 kunda, byudjet 2 mln so'm" } });
ok(tz.suggestedBudgetUzs === 2000000 && tz.tags.includes("#lekala"), `generate-tz → budget ${tz.suggestedBudgetUzs}, tags ${tz.tags.join(" ")} (${tz.source})`);
const created = await call("POST", "/api/orders", { token: client, expect: 201, body: {
  title: "E2E: Erkaklar kostyumi lekalasi", rawDescription: tz.summary, budgetAmount: 2000000, deadlineDays: 10,
  structuredTz: tz, makeUrgentTop: true, topDurationDays: 14, provider: "click" } });
const orderId = created.order.id;
ok(created.payment.status === "Completed" && created.payment.amount === 58000, "14-day Top boost (58 000) paid via Click sandbox");
const topDays = (new Date(created.order.urgentUntil) - Date.now()) / 86400000;
ok(created.order.isUrgentTop && topDays > 13.9 && topDays <= 14, `order is SHOSHILINCH for 14 days (until ${created.order.urgentUntil})`);
await clientHub.next(e => e.name === "PaymentCompleted" && e.payload.referenceId === orderId, "PaymentCompleted");
ok(true, "PaymentCompleted pushed over SignalR");
const feed = await call("GET", "/api/orders", { token: designer });
ok(feed[0].isUrgentTop && feed.findIndex(o => o.id === orderId) < feed.findIndex(o => !o.isUrgentTop), "urgent orders are on top of the feed");

console.log("3. Proposals (PRO first)");
await call("POST", `/api/orders/${orderId}/proposals`, { token: designer, expect: 201,
  body: { proposedPrice: 1800000, proposedDays: 9, coverLetter: "Klassik kostyum lekalasida tajribam bor." } });
const proProposal = await call("POST", `/api/orders/${orderId}/proposals`, { token: pro, expect: 201,
  body: { proposedPrice: 2000000, proposedDays: 8, coverLetter: "CLO3D da tekshirilgan lekala va gradatsiya." } });
const proposals = await call("GET", `/api/orders/${orderId}/proposals`, { token: client });
ok(proposals[0].id === proProposal.id && proposals[0].isProPriority, "PRO proposal is listed first (starred)");

console.log("4. Anti-Leak chat (REST + SignalR)");
const unmutePro = () => call("POST", `/api/admin/users/${proMe.id}/unmute`, { token: admin, expect: 204 });
await unmutePro(); // keep re-runs independent: every 3rd violation mutes the seeded PRO designer for 24h
const leak = await call("POST", "/api/chat/messages", { token: pro, body: { orderId, content: "Menga +998 90 123 45 67 ga yozing" } });
ok(leak.delivered === false && leak.message.isBlocked && leak.warning, `phone number blocked: "${leak.warning}"`);
const tg = await call("POST", "/api/chat/messages", { token: pro, body: { orderId, content: "yoki telegramdan @madina_design" } });
ok(tg.delivered === false, "Telegram username blocked");
await unmutePro();
const t0 = performance.now();
const clean = await proHub.invoke("SendMessage", { orderId, receiverId: clientMe.id, content: "Assalomu alaykum! Narx 2 000 000 so'm, 8 kunda tayyor." });
ok(clean.delivered === true, "normal message (with a price) delivered via hub");
const received = await clientHub.next(e => e.name === "ReceiveMessage" && e.payload.id === clean.message.id, "ReceiveMessage");
const chatMs = received.at - t0;
ok(chatMs < 1000, `client received it in real time: ${chatMs.toFixed(0)} ms (target < 1 s)`);
await unmutePro();
const hubLeak = await proHub.invoke("SendMessage", { orderId, receiverId: clientMe.id, content: "karta 8600 1234 5678 9012" });
ok(hubLeak.delivered === false, "card number blocked over SignalR too");
await proHub.next(e => e.name === "MessageBlocked", "MessageBlocked");
await unmutePro();
const history = await call("GET", `/api/chat/${orderId}/messages?peerId=${proProposal.designerId}`, { token: client });
ok(history.length === 1 && !history.some(m => m.isBlocked), "client sees only the clean message");

console.log("4b. Portfolio upload → background AI tagging");
const uploadForm = imageForm(); uploadForm.append("title", "E2E eskiz"); uploadForm.append("description", "Ayollar ko'ylagi eskizi");
const uploaded = await call("POST", "/api/portfolio", { token: pro, expect: 201, form: uploadForm });
ok(uploaded.aiStatus === "Pending", "upload returns immediately (aiStatus Pending)");
const tagged = await proHub.next(e => e.name === "PortfolioItemUpdated" && e.payload.id === uploaded.id, "PortfolioItemUpdated", 30000);
ok(tagged.payload.aiStatus === "Done" && tagged.payload.aiTags.length > 0, `AI job tagged it: ${tagged.payload.aiTags.join(" ")}`);
await call("DELETE", `/api/portfolio/${uploaded.id}`, { token: pro, expect: 204 });

console.log("5. Escrow: accept → fund → submit (watermark)");
const contract = await call("POST", `/api/proposals/${proProposal.id}/accept`, { token: client, expect: 201 });
ok(contract.status === "AwaitingFunding" && contract.commissionPercent === 5, "contract created (AwaitingFunding, 5% estimate)");
const fund = await call("POST", `/api/contracts/${contract.id}/fund`, { token: client, body: { provider: "payme" } });
ok(fund.status === "Completed" && fund.amount === 2000000, "escrow funded via Payme sandbox");
await proHub.next(e => e.name === "ContractUpdated" && e.payload.contractId === contract.id && e.payload.status === "Funded", "ContractUpdated Funded");
ok(true, "designer notified (ContractUpdated: Funded)");
const submitted = await call("POST", `/api/contracts/${contract.id}/submit`, { token: pro, form: imageForm() });
ok(submitted.status === "Submitted" && submitted.previewStatus === "Processing", "work submitted (preview job queued)");
await clientHub.next(e => e.name === "ContractUpdated" && e.payload.contractId === contract.id && e.payload.previewStatus === "Ready", "preview Ready", 30000);
const ready = await call("GET", `/api/contracts/${contract.id}`, { token: client });
ok(ready.previewStatus === "Ready" && ready.watermarkedPreviewUrl && ready.autoReleaseAt, "Hangfire job built the watermarked preview; auto-release clock started");
ok(ready.originalityWarning === null, "original work: no originality warning");
const previewRes = await fetch(ready.watermarkedPreviewUrl);
ok(previewRes.ok && previewRes.headers.get("content-type")?.includes("image/jpeg"), "watermarked preview is publicly readable (MinIO)");
await call("GET", `/api/contracts/${contract.id}/deliverable`, { token: client, expect: 403 });
ok(true, "original file is locked for the client before approval");

console.log("6. Approve → commission, balance, Verified Work");
const approved = await call("POST", `/api/contracts/${contract.id}/approve`, { token: client });
ok(approved.status === "Approved", "contract Approved");
ok(approved.commissionAmount === 100000 && approved.designerNetAmount === 1900000, "5% PRO commission: 100 000 kept, 1 900 000 to designer");
const proAfter = await call("GET", "/api/auth/me", { token: pro });
ok(proAfter.designer.availableBalance === before.balance + 1900000, `designer balance +1 900 000 → ${proAfter.designer.availableBalance}`);
ok(proAfter.designer.completedOrdersCount === before.completed + 1, "CompletedOrdersCount incremented");
const portfolio = await call("GET", `/api/portfolio/designer/${proAfter.id}`);
ok(portfolio.some(p => p.isVerifiedWork && p.sourceContractId === contract.id), "Verified Work added to portfolio");
const link = await call("GET", `/api/contracts/${contract.id}/deliverable`, { token: client });
const original = await fetch(link.url);
ok(original.ok && Buffer.from(await original.arrayBuffer()).equals(PNG), "presigned link returns the original file");
const order = await call("GET", `/api/orders/${orderId}`);
ok(order.status === "Completed", "order Completed");
await call("POST", `/api/contracts/${contract.id}/review`, { token: client, expect: 201, body: { rating: 5, comment: "Juda sifatli lekala!" } });
await call("POST", `/api/contracts/${contract.id}/review`, { token: client, expect: 409, body: { rating: 1 } });
const proRated = await call("GET", "/api/auth/me", { token: pro });
const reviews = await call("GET", `/api/designers/${proMe.id}/reviews`);
ok(proRated.designer.ratingCount === before.ratings + 1 && reviews[0].rating === 5, `client rated the designer once (rating ${proRated.designer.rating}, ${proRated.designer.ratingCount} reviews)`);

console.log("7. Dispute → admin refunds client");
const order2 = (await call("POST", "/api/orders", { token: client, expect: 201, body: {
  title: "E2E: nizo uchun buyurtma", rawDescription: "Bolalar kurtkasi eskizi", budgetAmount: 500000, deadlineDays: 5, makeUrgentTop: false } })).order;
const p2 = await call("POST", `/api/orders/${order2.id}/proposals`, { token: designer, expect: 201,
  body: { proposedPrice: 500000, proposedDays: 5, coverLetter: "Eskizlarni 5 kunda tayyorlayman." } });
const c2 = await call("POST", `/api/proposals/${p2.id}/accept`, { token: client, expect: 201 });
await call("POST", `/api/contracts/${c2.id}/fund`, { token: client, body: { provider: "click" } });
// The designer "delivers" a copy of another designer's portfolio work → perceptual hash flags it (does not block).
const copied = demoResult.profile.portfolio.find(p => p.imageUrl);
const copyBytes = Buffer.from(await (await fetch(copied.imageUrl)).arrayBuffer());
const copyForm = new FormData(); copyForm.append("file", new Blob([copyBytes], { type: "image/png" }), "mening-ishim.png");
await call("POST", `/api/contracts/${c2.id}/submit`, { token: designer, form: copyForm });
await clientHub.next(e => e.name === "ContractUpdated" && e.payload.contractId === c2.id && e.payload.previewStatus === "Ready", "c2 preview Ready", 30000);
const c2Ready = await call("GET", `/api/contracts/${c2.id}`, { token: client });
ok(c2Ready.originalityWarning?.similarWorkId === copied.id && c2Ready.originalityWarning.similarityPercent >= 84,
  `originality warning: ${c2Ready.originalityWarning?.similarityPercent}% similar to "${c2Ready.originalityWarning?.similarWorkTitle}"`);
const dispute = await call("POST", `/api/contracts/${c2.id}/dispute`, { token: client, expect: 201,
  body: { reason: "Eskizlar TZ ga mos emas, ranglar boshqa." } });
ok(dispute.status === "Open", "dispute opened");
const details = await call("GET", `/api/admin/disputes/${dispute.id}`, { token: admin });
ok(details.contract.status === "Disputed" && details.originalFile?.url, "admin sees contract, chat and original file");
ok(details.contract.originalityWarning?.similarityPercent >= 84, "admin dispute panel shows the originality warning");
const resolved = await call("POST", `/api/admin/disputes/${dispute.id}/resolve`, { token: admin, body: { decision: "client", adminNote: "TZ bajarilmagan" } });
ok(resolved.status === "Refunded", "escrow refunded to client");

console.log("8. Designer boost 14 days");
const boost = await call("POST", "/api/billing/designer-boost", { token: designer, body: { provider: "payme", durationDays: 14 } });
const designerMe = await call("GET", "/api/auth/me", { token: designer });
const boostDays = (new Date(designerMe.designer.promotedUntil) - Date.now()) / 86400000;
ok(boost.amount === 50000 && designerMe.designer.isPromoted && boostDays > 13.9, "designer boost: 50 000 so'm for 14 days");
await call("POST", "/api/billing/designer-boost", { token: designer, body: { durationDays: 10 }, expect: 400 });
ok(true, "only 7 or 14 days are accepted");

console.log("9. Admin dashboard");
const stats = await call("GET", "/api/admin/stats", { token: admin });
ok(stats.finance.commissionRevenue >= 100000 && stats.finance.topOrderRevenue >= 29000, `revenue: commission ${stats.finance.commissionRevenue}, top ${stats.finance.topOrderRevenue}, total ${stats.finance.totalPlatformRevenue}`);
const blocked = await call("GET", "/api/admin/blocked-messages", { token: admin });
ok(blocked.length >= 2, `Anti-Leak journal has ${blocked.length} blocked message(s)`);

console.log("10. Performance");
const samples = [];
for (let i = 0; i < 30; i++) {
  for (const path of ["/api/orders", "/api/designers", `/api/orders/${orderId}`]) {
    const t = performance.now();
    await call("GET", path, { token: designer });
    samples.push(performance.now() - t);
  }
}
const avg = samples.reduce((a, b) => a + b, 0) / samples.length;
const p95 = samples.sort((a, b) => a - b)[Math.floor(samples.length * 0.95)];
ok(avg < 300, `REST average ${avg.toFixed(1)} ms, p95 ${p95.toFixed(1)} ms over ${samples.length} requests (target < 300 ms)`);

await Promise.all([clientHub.stop(), proHub.stop()]);
console.log(`\nAll ${passed} checks passed ✔`);
