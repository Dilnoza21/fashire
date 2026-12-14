#!/usr/bin/env node
// End-to-end smoke test for the Fashire backend (Node 18+, no dependencies).
//   node scripts/e2e-smoke.mjs [baseUrl]
// Requires the API running in Development mode (demo login enabled) with fresh or seeded data.
//
// Happy path: order (+Top boost) → proposals (PRO first) → Anti-Leak block → escrow fund → watermarked submit
//             → approve (5% PRO commission, balance, Verified Work) → presigned original.
// Dispute path: second contract → dispute → admin refunds client.

const BASE = (process.argv[2] ?? process.env.API_URL ?? "http://localhost:5000").replace(/\/$/, "");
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

const login = async (role, phone) => (await call("POST", "/api/auth/demo-login", { body: { role, phone } })).accessToken;

// 64×64 PNG used as the designer's "finished work".
const PNG = Buffer.from(
  "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAIAAAAlC+aJAAAAT0lEQVR42u3PQQkAAAgEsAtmCGMbywi+hcEKLFP9WgQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQELgu8Q0E84j5RcwAAAABJRU5ErkJggg==",
  "base64");
const imageForm = () => { const f = new FormData(); f.append("file", new Blob([PNG], { type: "image/png" }), "final-lekala.png"); return f; };

console.log(`Fashire E2E smoke test → ${BASE}\n`);

console.log("1. Auth (demo login + OTP)");
const rnd = String(Math.floor(1000000 + Math.random() * 8999999));
const otp = await call("POST", "/api/auth/send-otp", { body: { phone: `+998 91 ${rnd}` } });
ok(otp.sandbox === true, "send-otp works in sandbox mode");
const newUser = await call("POST", "/api/auth/verify-otp", { body: { phone: `91${rnd}`, code: "12345", role: "Client", fullName: "E2E Mijoz" } });
ok(newUser.accessToken && newUser.user.role === "Client", "verify-otp 12345 registers a new client");
const client = await login("Client", "+998900000004");
const pro = await login("Designer", "+998900000002");
// Fresh non-PRO designer per run (the free plan allows only 5 proposals a month).
const rnd2 = String(Math.floor(1000000 + Math.random() * 8999999));
const designer = (await call("POST", "/api/auth/verify-otp", { body: { phone: `93${rnd2}`, code: "12345", role: "Designer", fullName: "E2E Dizayner" } })).accessToken;
const admin = await login("Admin", "+998900000001");
const proMe = await call("GET", "/api/auth/me", { token: pro });
ok(proMe.designer.isPro === true, "seeded designer #2 is PRO");
const before = { balance: proMe.designer.availableBalance, completed: proMe.designer.completedOrdersCount };

console.log("2. AI TZ + order with SHOSHILINCH/Top (29 000 so'm)");
const tz = await call("POST", "/api/orders/generate-tz", { token: client,
  body: { text: "Erkaklar kostyumi uchun lekala va eskiz kerak, 48-56 o'lchamlar. 10 kunda, byudjet 2 mln so'm" } });
ok(tz.suggestedBudgetUzs === 2000000 && tz.tags.includes("#lekala"), `generate-tz → budget ${tz.suggestedBudgetUzs}, tags ${tz.tags.join(" ")} (${tz.source})`);
const created = await call("POST", "/api/orders", { token: client, expect: 201, body: {
  title: "E2E: Erkaklar kostyumi lekalasi", rawDescription: tz.summary, budgetAmount: 2000000, deadlineDays: 10,
  structuredTz: tz, makeUrgentTop: true, provider: "click" } });
const orderId = created.order.id;
ok(created.payment.status === "Completed" && created.payment.amount === 29000, "Top boost paid via Click sandbox");
ok(created.order.isUrgentTop, "order is marked SHOSHILINCH");
const feed = await call("GET", "/api/orders", { token: designer });
ok(feed[0].isUrgentTop && feed.findIndex(o => o.id === orderId) < feed.findIndex(o => !o.isUrgentTop), "urgent orders are on top of the feed");

console.log("3. Proposals (PRO first)");
await call("POST", `/api/orders/${orderId}/proposals`, { token: designer, expect: 201,
  body: { proposedPrice: 1800000, proposedDays: 9, coverLetter: "Klassik kostyum lekalasida tajribam bor." } });
const proProposal = await call("POST", `/api/orders/${orderId}/proposals`, { token: pro, expect: 201,
  body: { proposedPrice: 2000000, proposedDays: 8, coverLetter: "CLO3D da tekshirilgan lekala va gradatsiya." } });
const proposals = await call("GET", `/api/orders/${orderId}/proposals`, { token: client });
ok(proposals[0].id === proProposal.id && proposals[0].isProPriority, "PRO proposal is listed first (starred)");

console.log("4. Anti-Leak chat");
const unmutePro = () => call("POST", `/api/admin/users/${proMe.id}/unmute`, { token: admin, expect: 204 });
await unmutePro(); // keep re-runs independent: every 3rd violation mutes the seeded PRO designer for 24h
const leak = await call("POST", "/api/chat/messages", { token: pro, body: { orderId, content: "Menga +998 90 123 45 67 ga yozing" } });
ok(leak.delivered === false && leak.message.isBlocked && leak.warning, `phone number blocked: "${leak.warning}"`);
const tg = await call("POST", "/api/chat/messages", { token: pro, body: { orderId, content: "yoki telegramdan @madina_design" } });
ok(tg.delivered === false, "Telegram username blocked");
await unmutePro();
const clean = await call("POST", "/api/chat/messages", { token: pro, body: { orderId, content: "Assalomu alaykum! Narx 2 000 000 so'm, 8 kunda tayyor." } });
ok(clean.delivered === true, "normal message (with a price) delivered");
const history = await call("GET", `/api/chat/${orderId}/messages?peerId=${proProposal.designerId}`, { token: client });
ok(history.length === 1 && !history.some(m => m.isBlocked), "client sees only the clean message");

console.log("5. Escrow: accept → fund → submit (watermark)");
const contract = await call("POST", `/api/proposals/${proProposal.id}/accept`, { token: client, expect: 201 });
ok(contract.status === "AwaitingFunding" && contract.commissionPercent === 5, "contract created (AwaitingFunding, 5% estimate)");
const fund = await call("POST", `/api/contracts/${contract.id}/fund`, { token: client, body: { provider: "payme" } });
ok(fund.status === "Completed" && fund.amount === 2000000, "escrow funded via Payme sandbox");
const submitted = await call("POST", `/api/contracts/${contract.id}/submit`, { token: pro, form: imageForm() });
ok(submitted.status === "Submitted" && submitted.watermarkedPreviewUrl, "work submitted, preview generated");
const previewRes = await fetch(submitted.watermarkedPreviewUrl);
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

console.log("7. Dispute → admin refunds client");
const order2 = (await call("POST", "/api/orders", { token: client, expect: 201, body: {
  title: "E2E: nizo uchun buyurtma", rawDescription: "Bolalar kurtkasi eskizi", budgetAmount: 500000, deadlineDays: 5, makeUrgentTop: false } })).order;
const p2 = await call("POST", `/api/orders/${order2.id}/proposals`, { token: designer, expect: 201,
  body: { proposedPrice: 500000, proposedDays: 5, coverLetter: "Eskizlarni 5 kunda tayyorlayman." } });
const c2 = await call("POST", `/api/proposals/${p2.id}/accept`, { token: client, expect: 201 });
await call("POST", `/api/contracts/${c2.id}/fund`, { token: client, body: { provider: "click" } });
await call("POST", `/api/contracts/${c2.id}/submit`, { token: designer, form: imageForm() });
const dispute = await call("POST", `/api/contracts/${c2.id}/dispute`, { token: client, expect: 201,
  body: { reason: "Eskizlar TZ ga mos emas, ranglar boshqa." } });
ok(dispute.status === "Open", "dispute opened");
const details = await call("GET", `/api/admin/disputes/${dispute.id}`, { token: admin });
ok(details.contract.status === "Disputed" && details.originalFile?.url, "admin sees contract, chat and original file");
const resolved = await call("POST", `/api/admin/disputes/${dispute.id}/resolve`, { token: admin, body: { decision: "client", adminNote: "TZ bajarilmagan" } });
ok(resolved.status === "Refunded", "escrow refunded to client");

console.log("8. Admin dashboard");
const stats = await call("GET", "/api/admin/stats", { token: admin });
ok(stats.finance.commissionRevenue >= 100000 && stats.finance.topOrderRevenue >= 29000, `revenue: commission ${stats.finance.commissionRevenue}, top ${stats.finance.topOrderRevenue}, total ${stats.finance.totalPlatformRevenue}`);
const blocked = await call("GET", "/api/admin/blocked-messages", { token: admin });
ok(blocked.length >= 2, `Anti-Leak journal has ${blocked.length} blocked message(s)`);

console.log(`\nAll ${passed} checks passed ✔`);
