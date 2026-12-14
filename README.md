# Fashire

**An escrow-protected freelance marketplace for fashion designers in Uzbekistan.**
*Moda dizaynerlari va buyurtmachilar uchun kafolatli frilans platformasi (MVP).*

Clients (sewing factories, clothing brands, shops) post jobs. Designers (pattern makers, sketch artists, 3D modelers) apply, chat, and deliver. The money sits in escrow until the client accepts the work, and every completed deal becomes a **verified work** entry on the designer's public portfolio.

| Problem | What Fashire does |
|---|---|
| Clients and designers don't trust each other with money | **Escrow.** The client pays the platform via Payme/Click. The designer delivers a **watermarked preview**. The money is released only after the client approves, or automatically 5 days later if the client doesn't respond. |
| Contacts leak off-platform, so the platform loses the deal | **Anti-Leak chat.** Phone numbers, `@usernames`, links, e-mails, bank cards and even spelled-out digits are blocked in real time. The third violation mutes the sender for 24 hours. |
| Portfolios can't be trusted | **Verified Work.** Every approved contract adds a "platform-verified" item to the designer's portfolio and raises their skill score. |
| Clients can't write a clear spec (TZ) | **AI assistant.** Claude turns free text into a structured TZ and tags portfolio images (`#eskiz`, `#lekala`, `#3d`…). |

> **Status:** the **backend is complete** and covered by unit and end-to-end tests. The **Next.js web app** (`web/`) covers the client flow, AI matching, designer profiles, escrow contracts and chat. The Flutter designer app (`mobile/`) is the next milestone (see [Roadmap](#roadmap)).

---

## Contents

- [Hakaton demo](#hakaton-demo)
- [Tech stack](#tech-stack)
- [Architecture](#architecture)
- [Quick start](#quick-start)
- [Demo accounts](#demo-accounts)
- [Configuration](#configuration)
- [API overview](#api-overview)
- [Real-time chat (SignalR)](#real-time-chat-signalr)
- [Business rules](#business-rules)
- [Testing](#testing)
- [Troubleshooting](#troubleshooting)
- [Roadmap](#roadmap)

---

## Hakaton demo

**Ishga tushirish** (API kalitisiz ham to'liq ishlaydi — barcha AI funksiyalarida kalit so'zga asoslangan zaxira rejim bor):

```bash
docker compose up -d                                   # PostgreSQL, Redis, MinIO
cd backend && dotnet run --project src/Host.Api        # migratsiya + demo ma'lumotlar avtomatik
cd ../scripts && npm install && node e2e-smoke.mjs --demo
cd ../web && npm install && npm run dev                # frontend: http://localhost:3000
```

Claude bilan ishlatish uchun API'ni `Ai__AnthropicApiKey=<kalit>` muhit o'zgaruvchisi bilan ishga tushiring.

**Demo ssenariy (≈60 soniya):**
1. Buyurtmachi ("Ipak Yo'li" fabrikasi) bitta gap yozadi: *"Ayollar uchun kuzgi palto, oversize siluet, 42–52 o'lchamlar, 50 dona partiya. Lekala va gradatsiya kerak, texnologik karta bilan."*
2. `POST /api/orders/generate-tz` → **tech pack qoralamasi**: kiyim turi, siluet, o'lchamlar, partiya, kerakli ishlar, murakkablik, bozor narxi taxmini va dizayner aniqlashtirishi kerak bo'lgan bandlar. Ixtiyoriy referens rasm (eskiz/foto) ham beriladi.
3. Buyurtma yaratiladi → `GET /api/orders/{id}/matches` → **eng mos 3 dizayner**: 0–100 ball, o'zbekcha sabab, mos ko'nikmalar va ish rasmlari. Ustki kiyim konstruktori Nodira Yusupova 1-o'rinda.
4. Dizayner profilida **uslub xulosasi** (uslub kalit so'zlari, kiyim turlari, texnikalar).
5. (To'liq E2E'da) dizayner boshqa dizaynerning ishini nusxalab topshirsa, mijoz va admin **"nusxa bo'lishi mumkin" ogohlantirishini** ko'radi.

**AI funksiyalari va nega ularni Excel yoki Telegram bilan qilib bo'lmaydi:**

| Funksiya | Nima qiladi | Nega Excel/Telegram'da bo'lmaydi |
|---|---|---|
| **Tech pack qoralamasi** | Oddiy matn (va referens rasm) → kiyim turi, siluet, matolar, o'lchamlar, partiya, konstruktiv detallar, kerakli ishlar, murakkablik, narx taxmini, yetishmayotgan ma'lumotlar | Telegram'da mijoz "palto kerak" deb yozadi va dizayner 10 ta savol beradi; bu yerda AI moda tilida tuzilgan TZ beradi va o'ylab topmasdan nimasi yetishmasligini aytadi |
| **Uslub profili (Vision AI)** | Har bir portfolio rasmidan ish turi, kiyim turi, siluet, uslub va texnikalarni aniqlaydi; dizayner bo'yicha xulosa (tasdiqlangan ishlar 2×) | Excel'da dizaynerning "uslubi" yo'q — faqat u o'zi yozgan so'zlar bor; bu yerda uslub haqiqiy ishlaridan va platformada tasdiqlangan buyurtmalaridan olinadi |
| **Dizayner moslashtirish** | Buyurtmaning tech packi bilan har bir dizaynerning haqiqiy portfoliosini solishtiradi, AI esa top 3 ni sabablari bilan tanlaydi | Telegram kanalida eng baland ovozli dizayner yutadi; bu yerda aynan shu kiyim turi va ish turi bo'yicha isbotlangan tajriba yutadi |
| **Originallik tekshiruvi** | Topshirilgan rasmning perceptual hashini platformadagi boshqa dizaynerlarning barcha ishlari bilan solishtiradi (o'lcham o'zgarsa yoki suv belgisi qo'yilsa ham taniydi) | Nusxa ko'chirilgan lekala yoki eskizni ko'z bilan minglab ishlar orasidan topib bo'lmaydi; bu yerda pul o'tkazilishidan oldin avtomatik ogohlantirish chiqadi |

**API kalitisiz (zaxira rejim):** tech pack, uslub profili va moslashtirish kalit so'z va qoidalar bilan ishlaydi; referens rasm va portfolio rasmlari mazmuni tahlil qilinmaydi (faqat sarlavha/tavsif matni). Originallik tekshiruvi AI'ga bog'liq emas, har doim ishlaydi.

---

## Tech stack

| Layer | Technology |
|---|---|
| API | ASP.NET Core **.NET 10**, controllers + Swagger, JWT auth |
| Data | **PostgreSQL 16** + EF Core 10 (migrations, `jsonb`) |
| Cache / sessions | **Redis 7**: OTP codes, rotating refresh tokens, SignalR backplane, online presence |
| Files | **MinIO** (S3 API): public `public-previews`, private `private-deliverables` |
| Real-time | **SignalR** hub `/hubs/chat` (Redis backplane): chat + `ContractUpdated` / `PortfolioItemUpdated` / `PaymentCompleted` events |
| Background jobs | **Hangfire** (PostgreSQL storage), dashboard at `/hangfire`: watermark previews, AI image tags, auto-release, expiry |
| Payments | **Payme Merchant API** (JSON-RPC) and **Click SHOP-API** callbacks, plus sandbox adapters |
| Images | **SixLabors.ImageSharp** (watermarks, thumbnails) |
| Domain events | **MediatR** notifications (Observer) |
| AI | **Claude** via the official Anthropic C# SDK (structured outputs + vision), with an offline keyword fallback |
| Web *(planned)* | Next.js 15, TypeScript, Tailwind, shadcn/ui |
| Mobile *(planned)* | Flutter 3, Riverpod/BLoC, Dio, SignalR client |

## Architecture

The backend is a **modular monolith**. Each module is its own project that owns its entities, EF configurations, services and event handlers. All modules share one PostgreSQL unit of work: modules use the base `DbContext` (`db.Set<T>()`), and `Host.Api` builds the concrete `AppDbContext` from every module's configurations.

```mermaid
flowchart LR
    subgraph Clients
        W[Next.js web<br/>client + admin]
        M[Flutter app<br/>designers]
    end
    W & M -->|REST + JWT| API
    W & M -->|SignalR /hubs/chat| API
    subgraph API[Host.Api]
        direction TB
        ID[Identity] --- PF[Portfolio] --- JB[Jobs]
        CT[Contracts] --- CH[Chat] --- BL[Billing] --- AI[AiAssistant]
    end
    API --> PG[(PostgreSQL)]
    API --> RD[(Redis)]
    API --> S3[(MinIO)]
    API -.-> EXT[Payme / Click<br/>Eskiz.uz SMS<br/>Claude API]
```

```text
fashion-freelance-mvp/
├── docker-compose.yml          # PostgreSQL 16, Redis 7, MinIO (+ optional "api" profile)
├── .env.example
├── scripts/
│   ├── e2e-smoke.mjs           # end-to-end test: REST + real SignalR client + latency
│   └── payment-callbacks.mjs   # plays Payme / Click against an API with merchant keys
├── docs/                       # original technical specification (TZ, PDF)
└── backend/
    ├── Dockerfile
    ├── Fashire.slnx
    ├── src/
    │   ├── Host.Api/           # Program.cs, controllers, ChatHub, presence, job scheduler, seeder, migrations
    │   ├── Shared/             # BaseEntity, Result<T>, integration events, IFileStorage, prices
    │   └── Modules/
    │       ├── Identity/       # users, designer profiles, SMS OTP (Eskiz adapter), JWT
    │       ├── Portfolio/      # portfolio uploads + AI tagging job, catalog, Verified Work observer
    │       ├── Jobs/           # orders, AI TZ, Top boost (7/14 days), proposals (5/month limit)
    │       ├── Contracts/      # escrow state machine, watermark job, disputes, reviews, auto-release
    │       ├── Chat/           # AntiLeakFilter + ChatService
    │       ├── Billing/        # Payme/Click adapters + merchant callbacks, commission strategies, PRO, ledger
    │       └── AiAssistant/    # Claude adapter + keyword fallback
    └── tests/Fashire.UnitTests # xUnit
```

**Design patterns**

| Pattern | Where |
|---|---|
| **Adapter** | `IPaymentGateway` → `PaymeSandboxAdapter`, `ClickSandboxAdapter`, `PaymeCheckoutAdapter`, `ClickCheckoutAdapter`. `ISmsSender` → `SandboxSmsSender`, `EskizSmsSender`. `IAiAssistant` → `ClaudeAiAssistant`, `KeywordAiAssistant` |
| **Strategy** | `ICommissionStrategy` → `StandardCommission` (10%), `ProCommission` (5%) |
| **State** | `EscrowStateMachine` transition table on `Contract` |
| **Observer** | `ContractApprovedEvent` → balance credit and commission ledger (Billing), Verified Work and skill score (Portfolio), order completed (Jobs). `PaymentCompletedEvent` → fund escrow / Top order / PRO / boost |

Real keys switch the adapters automatically. Without keys, everything runs in **sandbox mode**: the OTP is `12345`, payments succeed in one click, and AI uses keyword rules.

**Background work and real-time updates.** Slow work never blocks a request. Portfolio uploads return at once with `aiStatus: "Pending"`, and contract submissions with `previewStatus: "Processing"`. Hangfire jobs then add the AI tags and build the watermarked preview, and push `PortfolioItemUpdated` / `ContractUpdated` over SignalR. Events raised inside a request are sent only after the database commit, so a client that refetches on the event always sees the new state. TZ generation stays synchronous because the client is waiting for the result on screen.

## Quick start

**Prerequisites:** Docker Desktop and the [.NET 10 SDK](https://dotnet.microsoft.com/download). Node 18+ is needed only for the E2E script.

```bash
git clone https://github.com/Dilnoza21/fashire.git
cd fashire

# 1. Infrastructure: PostgreSQL, Redis, MinIO
cp .env.example .env
docker compose up -d

# 2. Backend: applies migrations, creates MinIO buckets and seeds demo data on first start
cd backend
dotnet run --project src/Host.Api      # Development profile → http://localhost:5000
```

Prefer containers only? `docker compose --profile api up -d --build` builds `backend/Dockerfile` and runs the API on port 5000 next to the infrastructure.

| URL | What |
|---|---|
| http://localhost:5000/swagger | Swagger UI (click **Authorize** and paste a JWT) |
| http://localhost:5000/hangfire | Hangfire dashboard (local requests only) |
| http://localhost:5000/health | Health check |
| http://localhost:9001 | MinIO console (`minioadmin` / `minioadmin123`) |
| `ws://localhost:5000/hubs/chat` | SignalR chat hub |

### Web frontend

```bash
cd web
npm install
cp .env.example .env.local      # NEXT_PUBLIC_API_URL=http://localhost:5000 (the default)
npm run dev                     # http://localhost:3000
npm run build && npm start      # production build
```

The API's CORS settings already allow `http://localhost:3000`. On `/login`, **Demo buyurtmachi** (+998900000004) and **Demo dizayner** (Nodira Yusupova, +998900000011) sign in with one click (dev OTP `12345`). Pages: `/client/new` (AI tech pack), `/orders/{id}` (AI matches, proposals), `/designers/{id}`, `/contracts/{id}` (escrow, watermark, originality, commission), `/chat/{orderId}`, `/client` (cabinet). See [web/README.md](web/README.md).

The launch profile binds to `localhost` only. To reach the API from a phone on your LAN, run with `--no-launch-profile`, which binds `http://*:5000` from `appsettings.json` (then set `ASPNETCORE_ENVIRONMENT=Development` yourself). Android emulator apps reach the API at `http://10.0.2.2:5000`. In that case set `Minio__PublicBaseUrl=http://10.0.2.2:9000` so preview image URLs resolve too.

## Demo accounts

The seeder creates these on the first run. In sandbox mode the OTP for **any** number is `12345`.

| Role | Phone | Notes |
|---|---|---|
| Admin | `+998900000001` | disputes, finance stats, Anti-Leak journal |
| Designer (PRO) | `+998900000002` | Madina Karimova: PRO (5% commission) and promoted |
| Designer | `+998900000003` | Jasur Rahimov: free plan (10%, 5 proposals/month) |
| Client | `+998900000004` | "Ipak Yo'li" sewing factory, 2 seeded orders (1 urgent) |
| Client | `+998900000005` | Nafis Brend shop, 1 seeded order |

One-click login (Development only, `Auth:EnableDemoLogin=true`):

```bash
curl -X POST localhost:5000/api/auth/demo-login -H "Content-Type: application/json" -d '{"role":"Client"}'
# role: Client | Designer | Admin   (optional "phone" picks a specific seeded user)
```

Regular sign-up flow: `POST /api/auth/send-otp {"phone":"+998901234567"}` → `POST /api/auth/verify-otp {"phone":"…","code":"12345","role":"Designer","fullName":"…"}`.

Every login returns an `accessToken` (valid 60 minutes) and a `refreshToken` (valid 30 days, stored hashed in Redis). `POST /api/auth/refresh {"refreshToken":"…"}` returns a new pair and invalidates the old refresh token. `POST /api/auth/logout` revokes it.

## Configuration

Settings live in `backend/src/Host.Api/appsettings.json`. Override any of them with environment variables in the form `Section__Key`.

| Key | Default | Purpose |
|---|---|---|
| `ConnectionStrings__Postgres` | `Host=localhost;Port=5432;…` | PostgreSQL |
| `ConnectionStrings__Redis` | `localhost:6379` | Redis (OTP, refresh tokens, SignalR backplane, presence) |
| `Jwt__Secret` | dev value | **Change in production** (≥ 32 chars) |
| `Jwt__AccessTokenMinutes` / `Jwt__RefreshTokenDays` | `60` / `30` | token lifetimes |
| `Auth__EnableDemoLogin` | `true` only in Development | one-click demo login |
| `Sms__EskizEmail`, `Sms__EskizPassword` | empty → sandbox | Eskiz.uz SMS; when set, real random OTPs are sent |
| `Payments__Payme__MerchantId`, `…__SecretKey` | empty → sandbox | real Payme checkout + Merchant API key |
| `Payments__Click__ServiceId`, `…__MerchantId`, `…__SecretKey` | empty → sandbox | real Click checkout + SHOP-API signature key |
| `Payments__Payme__AllowedIps__0…`, `Payments__Click__AllowedIps__0…` | empty → any IP | provider callback IPs or CIDR ranges. **Set in production** |
| `Ai__AnthropicApiKey` | empty → keyword fallback | Claude for TZ generation and image tagging |
| `Ai__Model` / `Ai__Effort` | `claude-opus-5-5` / `low` | model and effort level |
| `Minio__Endpoint`, `Minio__PublicBaseUrl` | `localhost:9000` | object storage (`PublicBaseUrl` is what browsers and phones see; presigned links are signed for it) |
| `Hangfire__Enabled` | `true` | background jobs (when `false`, jobs run in-process right away) |

## API overview

All endpoints are documented in Swagger. Errors use `application/problem+json` with a machine-readable `code` (for example `proposal_limit`, `chat_muted`, `invalid_state`).

| Area | Endpoints |
|---|---|
| **Auth** | `POST /api/auth/send-otp` · `POST /api/auth/verify-otp` · `POST /api/auth/demo-login` · `POST /api/auth/refresh` · `POST /api/auth/logout` · `GET /api/auth/me` |
| **Designers** | `GET /api/designers` (promoted → PRO → skill → rating) · `GET /api/designers/{id}` (with AI style summary) · `GET /api/designers/{id}/reviews` · `PUT /api/designers/me` |
| **Portfolio** | `POST /api/portfolio` (multipart, AI tags in the background) · `GET /api/portfolio/designer/{id}` · `GET /api/portfolio/my` · `DELETE /api/portfolio/{id}` |
| **Orders** | `POST /api/orders/generate-tz` (tech pack draft; optional `imageBase64` + `imageContentType` reference) · `GET /api/orders/{id}/matches` (AI top 3 designers; order owner / admin) · `POST /api/orders` (`makeUrgentTop`, `topDurationDays` 7/14) · `GET /api/orders` (feed, urgent first) · `GET /api/orders/my` · `GET /api/orders/{id}` · `POST /api/orders/{id}/boost-top` (`durationDays`) · `POST /api/orders/{id}/cancel` |
| **Proposals** | `POST /api/orders/{id}/proposals` · `GET /api/orders/{id}/proposals` (PRO first) · `GET /api/proposals/my` · `POST /api/proposals/{id}/accept` → contract · `POST /api/proposals/{id}/reject` |
| **Contracts** | `GET /api/contracts/my` · `GET /api/contracts/{id}` (incl. `originalityWarning`) · `POST …/fund` · `POST …/submit` (multipart) · `POST …/approve` · `POST …/review` (1–5 stars) · `POST …/dispute` · `GET …/deliverable` (presigned URL) |
| **Chat** | `GET /api/chat/conversations` · `GET /api/chat/presence?userIds=` · `GET /api/chat/{orderId}/messages?peerId=` · `POST /api/chat/messages` (REST fallback) |
| **Billing** | `GET /api/billing/pricing` · `POST /api/billing/pro` · `POST /api/billing/designer-boost` (`durationDays`) · `POST /api/billing/withdraw` · `GET /api/billing/transactions` |
| **Provider callbacks** | `POST /api/billing/payme` (Payme Merchant API) · `POST /api/billing/click/prepare` · `POST /api/billing/click/complete` |
| **Admin** | `GET /api/admin/stats` · `GET /api/admin/disputes` · `GET /api/admin/disputes/{id}` · `POST /api/admin/disputes/{id}/resolve` · `GET /api/admin/blocked-messages` · `GET /api/admin/users` · `POST /api/admin/users/{id}/unmute` |

Payment endpoints take `{"provider": "payme" | "click"}`. In sandbox mode the response is already `Completed`. With real keys it is `Pending` with a `checkoutUrl`, and the provider confirms it server to server:

- **Payme Merchant API** (`/api/billing/payme`, JSON-RPC 2.0): `CheckPerformTransaction`, `CreateTransaction`, `PerformTransaction`, `CancelTransaction`, `CheckTransaction`, `GetStatement`. Uses Basic auth `Paycom:{key}`, amounts in tiyin, the account field `transaction_id`, Payme's error codes (`-31001`, `-31003`, `-31007`, `-31008`, `-31050`, `-31051`, `-32504`…) and the 12-hour create timeout. A performed payment cannot be cancelled through Payme; refunds go through the dispute flow.
- **Click SHOP-API** (`/api/billing/click/prepare` and `/complete`, form-encoded): MD5 `sign_string` check, `merchant_prepare_id` round trip, and Click's error codes (`-1`, `-2`, `-4`, `-5`, `-6`, `-9`).
- Both are **idempotent**: a repeated callback never applies a purchase twice. Both check the caller's IP against `AllowedIps`. When the API runs behind a reverse proxy, `X-Forwarded-For` is honoured.

## Real-time chat (SignalR)

Connect to `/hubs/chat?access_token=<JWT>`.

| Direction | Name | Payload |
|---|---|---|
| client → server | `SendMessage` | `{ orderId, receiverId?, content }` (clients must pass the designer's `receiverId`) |
| client → server | `Typing` | `(orderId, receiverId)` |
| server → receiver | `ReceiveMessage` | message |
| server → sender | `MessageSent` | `{ message, delivered: true }` |
| server → sender | `MessageBlocked` | `{ message, delivered: false, warning, violationCount, mutedUntil }` |
| server → both parties | `ContractUpdated` | `{ contractId, orderId, status, previewStatus }`. Refetch `GET /api/contracts/{id}` |
| server → designer | `PortfolioItemUpdated` | portfolio item (AI tags ready) |
| server → payer | `PaymentCompleted` | `{ transactionId, purpose, amount, provider, referenceId }` |

Online status: a user is online while they have an open hub connection. Counters live in Redis, so they are shared by every API instance. Query them with `GET /api/chat/presence?userIds=a,b`.

A chat opens between an order's client and any designer who sent a proposal to it. Blocked messages are stored with `IsBlocked = true` for the admin journal and are never delivered. Anti-Leak stays active until the contract between the two parties is **Approved**.

## Business rules

### Monetization

| Revenue | Payer | Price | Rule |
|---|---|---|---|
| Deal commission | Designer | **10%** (free plan), **5%** (PRO) | at release: `Commission = Total × Rate`, `DesignerNet = Total − Commission` (rate from the designer's PRO status at release time) |
| PRO account | Designer | **49 000 so'm / 30 days** | 5% commission, unlimited proposals (free plan: 5/month), proposals listed first |
| Top order | Client | **29 000 so'm / 7 days**, 58 000 / 14 days | `SHOSHILINCH` badge, top of the order feed |
| Designer boost | Designer | **25 000 so'm / 7 days**, 50 000 / 14 days | top of the designer catalog |

The TZ allows ads for 7 or 14 days but prices only the 7-day option. The 14-day price is set to exactly 2× in `Shared/Payments/Money.cs`; change it there.

Renewing PRO or a boost early **extends** the current period. An hourly Hangfire job switches off expired flags.

### Escrow lifecycle

```mermaid
stateDiagram-v2
    [*] --> AwaitingFunding: client accepts proposal
    AwaitingFunding --> Funded: Payme/Click payment confirmed
    Funded --> Submitted: designer uploads work (preview job)
    Submitted --> Submitted: re-upload
    Submitted --> Approved: client approves / auto after 5 days
    Funded --> Disputed
    Submitted --> Disputed
    Disputed --> Approved: admin → designer
    Disputed --> Refunded: admin → client
    Approved --> [*]
    Refunded --> [*]
```

- **Submit:** the original goes to the private bucket and the contract shows `previewStatus: "Processing"`. A Hangfire job writes a downscaled (≤ 1200px, JPEG q60) copy with a diagonal `PREVIEW - PLATFORM ESCROW` grid to the public bucket, sets `previewStatus: "Ready"` and starts the 5-day auto-release clock. Non-image files (PDF, DXF patterns…) get a placeholder card. The client can approve only once the preview is ready.
- **Approve:** the commission is kept, the net amount is credited to `AvailableBalance`, and ledger rows (`EscrowRelease`, `CommissionFee`) are written. A clean thumbnail becomes a **Verified Work** portfolio item, `CompletedOrdersCount` and `SkillScore` go up, and the order becomes `Completed`.
- **Original file:** available to the client only after approval, as a 15-minute **presigned URL**. The designer and admin (for disputes) can always open it.
- **Auto-release:** an hourly Hangfire job approves `Submitted` contracts whose `AutoReleaseAt` (preview ready + 5 days) has passed.
- **Rating:** after approval the client can rate the designer once (1–5 stars and a comment). The average and count are shown in the catalog, the profile and proposals. Skills are derived from verified-work tags rather than stored as separate JSON.

### Anti-Leak filter

`AntiLeakFilter` is pure and uses compiled regexes (well under the 50 ms budget). It blocks:

| Rule | Examples |
|---|---|
| `phone` | `+998 90 123 45 67`, `901234567`, `(90) 123-45-67` |
| `card` | 13–19 digit runs, `8600…`, `9860…`, `5614…` |
| `username` | `@madina_design`, `@ user` |
| `link` | `http(s)://`, `www.`, `t.me`, `instagram.com`, `site.uz` |
| `email` | `name@gmail.com` |
| `messenger` | `telegramga yozing`, `WhatsApp`, `инстаграм` |
| `spelled_phone` | `to'qson bir bir ikki uch to'rt…`, `девять ноль один…` |

Prices are allowed: `1 500 000 so'm`, `2.000.000`, `1500000 сум`. The third violation (and every third after it) mutes the user's chat for 24 hours. An admin can lift the mute and reset the counter.

## Testing

```bash
# Unit tests (99): Anti-Leak, commission, escrow state machine, proposal limits, mutes, watermark + decoder hardening,
# AI fallback, tech pack, style profile, designer match scoring, perceptual hash, Click signatures, Payme auth,
# IP allow-list, ratings, ad pricing
cd backend && dotnet test

# End-to-end against a running API (Development mode): 53 checks, safe to re-run
cd scripts && npm install
node e2e-smoke.mjs                      # or: node e2e-smoke.mjs http://localhost:5000
node e2e-smoke.mjs --demo               # only the hackathon demo (tech pack → order → AI matches)

# Payme / Click callbacks against a second API instance that has (test) merchant keys
#   start it with: Urls=http://localhost:5001 Payments__Payme__MerchantId=test-merchant Payments__Payme__SecretKey=payme-test-key
#                  Payments__Click__ServiceId=777 Payments__Click__MerchantId=888 Payments__Click__SecretKey=click-test-key
node payment-callbacks.mjs http://localhost:5001      # 27 checks
```

The E2E script starts with the hackathon demo (AI tech pack → order → AI designer matches → style summary), then walks the full happy path: OTP sign-up → refresh-token rotation and logout → SignalR connections and presence → AI TZ → order with a 14-day Top boost → proposals (PRO first) → blocked phone, Telegram and card messages (REST and hub) → a real-time hub message (latency measured) → portfolio upload tagged by the background job → escrow funding (`ContractUpdated` pushed) → submit, with the preview built by a Hangfire job → approval with a 5% commission → designer balance → Verified Work → presigned original → rating. It then runs a dispute in which the designer delivers a copy of another designer's work (originality warning for the client and the admin) and the admin refunds, buys a 14-day designer boost, checks the admin finance stats, and measures REST latency.

Measured on a laptop (Docker infrastructure, API in Development): hub message delivery **≈ 20 ms** (target < 1 s), REST average **≈ 6 ms**, p95 **≈ 8 ms** (target < 300 ms). This is a single-user smoke measurement, not a load test.

## Troubleshooting

| Symptom | Fix |
|---|---|
| `password authentication failed for user "postgres"` | A local PostgreSQL already uses port 5432. Set `POSTGRES_PORT=5433` in `.env`, run `docker compose up -d`, and start the API with the environment variable `ConnectionStrings__Postgres` set to `Host=localhost;Port=5433;Database=fashion_mvp_db;Username=postgres;Password=postgres123`. |
| `pull access denied for minio/minio` | MinIO no longer publishes community images on Docker Hub. The compose file defaults to `cgr.dev/chainguard/minio:latest`. Override it with `MINIO_IMAGE=` in `.env` if needed. |
| Previews show stripes instead of text | The host has no fonts installed (slim Linux images). Install a font package such as `fonts-dejavu-core` (the API Dockerfile already does). |
| Preview links from the API container don't open | `Minio__PublicBaseUrl` must be an address the browser or phone can reach (default `http://localhost:9000`; set `MINIO_PUBLIC_URL` in `.env`). |
| `localhost:5000` refused from Node or a browser | The API listens on `http://*:5000` (IPv4 and IPv6). Make sure nothing else is using port 5000. |

## Roadmap

- [x] Infrastructure (Docker Compose), sandbox adapters (Payme/Click, SMS, AI)
- [x] Backend: auth with refresh tokens, portfolio + AI tags, orders + AI TZ, proposals, Anti-Leak chat, escrow + watermark, commission, PRO/boosts (7/14 days), disputes, ratings, Hangfire jobs, seed data
- [x] Payme Merchant API and Click SHOP-API callbacks, Redis SignalR backplane and presence, API Dockerfile
- [x] Unit tests, E2E smoke test (REST + SignalR), payment callback test
- [x] Fashion AI: tech pack drafts (text + reference image), Vision style profiles, AI designer matching, originality check (perceptual hash)
- [x] **Web** (Next.js 15): login with demo buttons, AI tech pack order form with Top option, AI designer matching, proposals, designer portfolio with style summary, escrow contract (payment modal, watermark preview, originality, commission, approve/dispute), real-time Anti-Leak chat, cabinet
- [ ] **Web admin panel** (finance cards, disputes, blocked-message log): the API is ready (`/api/admin/*`), the UI is not built yet
- [ ] **Mobile** (Flutter): order feed, proposals, chat with Anti-Leak banner, work upload, portfolio, PRO/boost purchase
- [ ] Production hardening: rate limiting, real payouts (withdrawal is sandbox), Payme/Click fiscalization data, a load test, ImageSharp upgrade (see below)

## Notes and licenses

- Third-party licenses: **SixLabors.ImageSharp** uses the Six Labors Split License (free for open source and for companies under USD 1M annual revenue). The project stays on **3.1.12** because 3.2+ needs a license key at build time. The known 3.1.x advisories are all in code paths the API never runs: TIFF is never decoded or encoded, ICC metadata is skipped, and HistogramEqualization is unused (see `backend/src/Modules/Portfolio/Imaging/SafeImageDecoding.cs` and `Directory.Build.props`). Upgrade once a license decision is made. **MinIO** is AGPLv3. **MediatR** is pinned to 12.x (Apache-2.0).
- When Claude declines a request or the API fails, the AI module falls back to keyword rules, so the platform never blocks on AI.
- Personal data stays in the deployment's own PostgreSQL and MinIO. For production, host them in Uzbekistan as required by the *Law on Personal Data* (see the TZ in `docs/`).
