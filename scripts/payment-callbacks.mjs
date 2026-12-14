#!/usr/bin/env node
// Plays the provider side of the real Payme Merchant API and Click SHOP-API against an API instance that runs
// with (test) merchant keys, i.e. not in sandbox mode:
//   PAYME_KEY=payme-test-key CLICK_KEY=click-test-key CLICK_SERVICE_ID=777 node payment-callbacks.mjs http://localhost:5001
// Checks auth/signatures, amount validation, the full state flow, idempotency, cancellation and GetStatement.
import { createHash } from "node:crypto";

const BASE = (process.argv[2] ?? "http://localhost:5001").replace(/\/$/, "");
const PAYME_KEY = process.env.PAYME_KEY ?? "payme-test-key";
const CLICK_KEY = process.env.CLICK_KEY ?? "click-test-key";
const CLICK_SERVICE = process.env.CLICK_SERVICE_ID ?? "777";
let passed = 0;
const ok = (c, m) => { if (!c) { console.error(`  ✗ ${m}`); process.exit(1); } passed++; console.log(`  ✓ ${m}`); };

async function api(method, path, { token, body, expect } = {}) {
  const res = await fetch(BASE + path, { method, headers: { "Content-Type": "application/json", ...(token && { Authorization: `Bearer ${token}` }) },
    body: body && JSON.stringify(body) });
  const data = await res.json().catch(() => null);
  if (expect ? res.status !== expect : !res.ok) { console.error(`  ✗ ${method} ${path} → ${res.status}`, data); process.exit(1); }
  return data;
}
const login = async (role, phone) => (await api("POST", "/api/auth/demo-login", { body: { role, phone } })).accessToken;

let rpcId = 0;
async function payme(method, params, key = PAYME_KEY) {
  const res = await fetch(`${BASE}/api/billing/payme`, { method: "POST",
    headers: { "Content-Type": "application/json", Authorization: "Basic " + Buffer.from(`Paycom:${key}`).toString("base64") },
    body: JSON.stringify({ jsonrpc: "2.0", id: ++rpcId, method, params }) });
  if (res.status !== 200) { console.error(`  ✗ ${method}: HTTP ${res.status} (Payme expects 200)`); process.exit(1); }
  return res.json();
}

async function click(action, f) {
  const sign = createHash("md5").update(`${f.click_trans_id}${CLICK_SERVICE}${f.secret ?? CLICK_KEY}${f.merchant_trans_id}${action === 1 ? f.merchant_prepare_id : ""}${f.amount}${action}${f.sign_time}`).digest("hex");
  const form = new URLSearchParams({ click_trans_id: f.click_trans_id, service_id: CLICK_SERVICE, click_paydoc_id: "1", merchant_trans_id: f.merchant_trans_id,
    amount: f.amount, action: String(action), error: String(f.error ?? 0), error_note: "", sign_time: f.sign_time, sign_string: sign,
    ...(action === 1 && { merchant_prepare_id: String(f.merchant_prepare_id) }) });
  const res = await fetch(`${BASE}/api/billing/click/${action === 0 ? "prepare" : "complete"}`, { method: "POST", body: form });
  return res.json();
}

console.log(`Payment callback test → ${BASE}\n`);
const designer = await login("Designer", "+998900000003");

console.log("Payme Merchant API");
const pro = await api("POST", "/api/billing/pro", { token: designer, body: { provider: "payme" } });
ok(pro.status === "Pending" && !pro.sandbox && pro.checkoutUrl?.startsWith("https://checkout.paycom.uz/"), "real mode: PRO payment is Pending with a Payme checkout link");
const decoded = Buffer.from(pro.checkoutUrl.split("/").pop(), "base64").toString();
ok(decoded.includes("m=test-merchant") && decoded.includes(`a=${pro.amount * 100}`), `checkout params: ${decoded.split(";c=")[0]}`);
const account = { transaction_id: pro.transactionId };
const tiyin = pro.amount * 100;

ok((await payme("CheckPerformTransaction", { amount: tiyin, account }, "wrong")).error.code === -32504, "wrong key → -32504");
ok((await payme("CheckPerformTransaction", { amount: tiyin + 100, account })).error.code === -31001, "wrong amount → -31001");
ok((await payme("CheckPerformTransaction", { amount: tiyin, account: { transaction_id: "nope" } })).error.code === -31050, "unknown account → -31050");
ok((await payme("CheckPerformTransaction", { amount: tiyin, account })).result.allow === true, "CheckPerformTransaction → allow");

const paymeId = "pm" + Date.now(), time = Date.now();
const created = await payme("CreateTransaction", { id: paymeId, time, amount: tiyin, account });
ok(created.result.state === 1, "CreateTransaction → state 1");
ok((await payme("CreateTransaction", { id: paymeId, time, amount: tiyin, account })).result.transaction === created.result.transaction, "CreateTransaction is idempotent");
ok((await payme("CreateTransaction", { id: paymeId + "x", time, amount: tiyin, account })).error.code === -31051, "second Payme transaction for the same payment → -31051");

const performed = await payme("PerformTransaction", { id: paymeId });
ok(performed.result.state === 2 && performed.result.perform_time > 0, "PerformTransaction → state 2");
const again = await payme("PerformTransaction", { id: paymeId });
ok(again.result.perform_time === performed.result.perform_time, "PerformTransaction is idempotent");
const me = await api("GET", "/api/auth/me", { token: designer });
ok(me.designer.isPro === true, "PRO activated by the Payme callback");
ok((await payme("CancelTransaction", { id: paymeId, reason: 5 })).error.code === -31007, "cancelling a performed (fulfilled) payment → -31007");
ok((await payme("CheckTransaction", { id: paymeId })).result.state === 2, "CheckTransaction → state 2");
const st = await payme("GetStatement", { from: time - 1000, to: time + 1000 });
ok(st.result.transactions.some(t => t.id === paymeId && t.amount === tiyin), "GetStatement lists the transaction");
ok((await payme("CheckTransaction", { id: "missing" })).error.code === -31003, "unknown Payme id → -31003");

const boost = await api("POST", "/api/billing/designer-boost", { token: designer, body: { provider: "payme", durationDays: 7 } });
const cancelId = "pc" + Date.now();
await payme("CreateTransaction", { id: cancelId, time: Date.now(), amount: boost.amount * 100, account: { transaction_id: boost.transactionId } });
const cancelled = await payme("CancelTransaction", { id: cancelId, reason: 3 });
ok(cancelled.result.state === -1, "CancelTransaction before perform → state -1");
ok((await payme("PerformTransaction", { id: cancelId })).error.code === -31008, "performing a cancelled transaction → -31008");

console.log("Click SHOP-API");
const top = await api("POST", "/api/billing/designer-boost", { token: designer, body: { provider: "click", durationDays: 14 } });
ok(top.status === "Pending" && top.checkoutUrl?.includes("service_id=777"), "real mode: boost payment is Pending with a Click checkout link");
const base = { click_trans_id: String(Date.now()), merchant_trans_id: top.transactionId, amount: top.amount.toFixed(2), sign_time: "2026-12-14 12:00:00" };
ok((await click(0, { ...base, secret: "bad" })).error === -1, "bad signature → -1");
ok((await click(0, { ...base, amount: "1.00" })).error === -2, "wrong amount → -2");
ok((await click(0, { ...base, merchant_trans_id: "00000000000000000000000000000000" })).error === -5, "unknown payment → -5");
const prep = await click(0, base);
ok(prep.error === 0 && prep.merchant_prepare_id, "Prepare → merchant_prepare_id");
ok((await click(1, { ...base, merchant_prepare_id: 1 })).error === -6, "Complete with a wrong prepare id → -6");
const before = (await api("GET", "/api/auth/me", { token: designer })).designer.promotedUntil;
const done = await click(1, { ...base, merchant_prepare_id: prep.merchant_prepare_id });
ok(done.error === 0 && done.merchant_confirm_id === prep.merchant_prepare_id, "Complete → success");
ok((await click(1, { ...base, merchant_prepare_id: prep.merchant_prepare_id })).error === -4, "repeated Complete → -4 Already paid (applied once)");
const after = (await api("GET", "/api/auth/me", { token: designer })).designer.promotedUntil;
const added = (new Date(after) - new Date(before ?? Date.now())) / 86400000;
ok(added > 13.9 && added < 14.1, `designer boost extended by 14 days (${added.toFixed(2)})`);

console.log(`\nAll ${passed} payment callback checks passed ✔`);
