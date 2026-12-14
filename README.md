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

> **Status:** the **backend is complete** and covered by unit and end-to-end tests. The Next.js web app (`web/`) and the Flutter designer app (`mobile/`) are the next milestones (see [Roadmap](#roadmap)).

---

## Contents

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

## Tech stack

| Layer | Technology |
|---|---|
| API | ASP.NET Core **.NET 10**, controllers + Swagger, JWT auth |
| Data | **PostgreSQL 16** + EF Core 10 (migrations, `jsonb`) |
| Cache / OTP | **Redis 7** (`IDistributedCache`) |
| Files | **MinIO** (S3 API): public `public-previews`, private `private-deliverables` |
| Real-time | **SignalR** hub `/hubs/chat` |
| Background jobs | **Hangfire** (PostgreSQL storage), dashboard at `/hangfire` |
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
├── docker-compose.yml          # PostgreSQL 16, Redis 7, MinIO
├── .env.example
├── scripts/e2e-smoke.mjs       # end-to-end test against a running API
├── docs/                       # original technical specification (TZ, PDF)
└── backend/
    ├── Fashire.slnx
    ├── src/
    │   ├── Host.Api/           # Program.cs, controllers, ChatHub, Hangfire jobs, seeder, migrations
    │   ├── Shared/             # BaseEntity, Result<T>, integration events, IFileStorage, prices
    │   └── Modules/
    │       ├── Identity/       # users, designer profiles, SMS OTP (Eskiz adapter), JWT
    │       ├── Portfolio/      # portfolio uploads + AI tags, catalog, Verified Work observer
    │       ├── Jobs/           # orders, AI TZ, Top boost, proposals (5/month limit)
    │       ├── Contracts/      # escrow state machine, watermark, disputes, auto-release
    │       ├── Chat/           # AntiLeakFilter + ChatService
    │       ├── Billing/        # Payme/Click adapters, commission strategies, PRO, ledger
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

| URL | What |
|---|---|
| http://localhost:5000/swagger | Swagger UI (click **Authorize** and paste a JWT) |
| http://localhost:5000/hangfire | Hangfire dashboard (local requests only) |
| http://localhost:5000/health | Health check |
| http://localhost:9001 | MinIO console (`minioadmin` / `minioadmin123`) |
| `ws://localhost:5000/hubs/chat` | SignalR chat hub |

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

## Configuration

Settings live in `backend/src/Host.Api/appsettings.json`. Override any of them with environment variables in the form `Section__Key`.

| Key | Default | Purpose |
|---|---|---|
| `ConnectionStrings__Postgres` | `Host=localhost;Port=5432;…` | PostgreSQL |
| `ConnectionStrings__Redis` | `localhost:6379` | Redis (OTP codes) |
| `Jwt__Secret` | dev value | **Change in production** (≥ 32 chars) |
| `Auth__EnableDemoLogin` | `true` only in Development | one-click demo login |
| `Sms__EskizEmail`, `Sms__EskizPassword` | empty → sandbox | Eskiz.uz SMS; when set, real random OTPs are sent |
| `Payments__Payme__MerchantId`, `…__SecretKey` | empty → sandbox | real Payme checkout links |
| `Payments__Click__ServiceId`, `…__MerchantId`, `…__SecretKey` | empty → sandbox | real Click checkout links |
| `Payments__WebhookSecret` | `dev-webhook-secret` | HMAC secret for payment webhooks |
| `Ai__AnthropicApiKey` | empty → keyword fallback | Claude for TZ generation and image tagging |
| `Ai__Model` / `Ai__Effort` | `claude-opus-5-5` / `low` | model and effort level |
| `Minio__Endpoint`, `Minio__PublicBaseUrl` | `localhost:9000` | object storage |
| `Hangfire__Enabled` | `true` | background jobs |

## API overview

All endpoints are documented in Swagger. Errors use `application/problem+json` with a machine-readable `code` (for example `proposal_limit`, `chat_muted`, `invalid_state`).

| Area | Endpoints |
|---|---|
| **Auth** | `POST /api/auth/send-otp` · `POST /api/auth/verify-otp` · `POST /api/auth/demo-login` · `GET /api/auth/me` |
| **Designers** | `GET /api/designers` (promoted → PRO → skill) · `GET /api/designers/{id}` · `PUT /api/designers/me` |
| **Portfolio** | `POST /api/portfolio` (multipart, AI tags) · `GET /api/portfolio/designer/{id}` · `GET /api/portfolio/my` · `DELETE /api/portfolio/{id}` |
| **Orders** | `POST /api/orders/generate-tz` · `POST /api/orders` (`makeUrgentTop`) · `GET /api/orders` (feed, urgent first) · `GET /api/orders/my` · `GET /api/orders/{id}` · `POST /api/orders/{id}/boost-top` · `POST /api/orders/{id}/cancel` |
| **Proposals** | `POST /api/orders/{id}/proposals` · `GET /api/orders/{id}/proposals` (PRO first) · `GET /api/proposals/my` · `POST /api/proposals/{id}/accept` → contract · `POST /api/proposals/{id}/reject` |
| **Contracts** | `GET /api/contracts/my` · `GET /api/contracts/{id}` · `POST …/fund` · `POST …/submit` (multipart) · `POST …/approve` · `POST …/dispute` · `GET …/deliverable` (presigned URL) |
| **Chat** | `GET /api/chat/conversations` · `GET /api/chat/{orderId}/messages?peerId=` · `POST /api/chat/messages` (REST fallback) |
| **Billing** | `GET /api/billing/pricing` · `POST /api/billing/pro` · `POST /api/billing/designer-boost` · `POST /api/billing/withdraw` · `GET /api/billing/transactions` · `POST /api/billing/webhooks/{provider}` |
| **Admin** | `GET /api/admin/stats` · `GET /api/admin/disputes` · `GET /api/admin/disputes/{id}` · `POST /api/admin/disputes/{id}/resolve` · `GET /api/admin/blocked-messages` · `GET /api/admin/users` · `POST /api/admin/users/{id}/unmute` |

Payment endpoints take `{"provider": "payme" | "click"}`. In sandbox mode the response is already `Completed`. With real keys it returns a `checkoutUrl`, and the payment is confirmed by the webhook. Webhooks are verified with HMAC-SHA256 (`X-Signature` header) and processed **idempotently**.

## Real-time chat (SignalR)

Connect to `/hubs/chat?access_token=<JWT>`.

| Direction | Name | Payload |
|---|---|---|
| client → server | `SendMessage` | `{ orderId, receiverId?, content }` (clients must pass the designer's `receiverId`) |
| client → server | `Typing` | `(orderId, receiverId)` |
| server → receiver | `ReceiveMessage` | message |
| server → sender | `MessageSent` | `{ message, delivered: true }` |
| server → sender | `MessageBlocked` | `{ message, delivered: false, warning, violationCount, mutedUntil }` |

A chat opens between an order's client and any designer who sent a proposal to it. Blocked messages are stored with `IsBlocked = true` for the admin journal and are never delivered. Anti-Leak stays active until the contract between the two parties is **Approved**.

## Business rules

### Monetization

| Revenue | Payer | Price | Rule |
|---|---|---|---|
| Deal commission | Designer | **10%** (free plan), **5%** (PRO) | at release: `Commission = Total × Rate`, `DesignerNet = Total − Commission` (rate from the designer's PRO status at release time) |
| PRO account | Designer | **49 000 so'm / 30 days** | 5% commission, unlimited proposals (free plan: 5/month), proposals listed first |
| Top order | Client | **29 000 so'm / 7 days** | `SHOSHILINCH` badge, top of the order feed |
| Designer boost | Designer | **25 000 so'm / 7 days** | top of the designer catalog |

Renewing PRO or a boost early **extends** the current period. An hourly Hangfire job switches off expired flags.

### Escrow lifecycle

```mermaid
stateDiagram-v2
    [*] --> AwaitingFunding: client accepts proposal
    AwaitingFunding --> Funded: Payme/Click payment confirmed
    Funded --> Submitted: designer uploads work (watermarked preview)
    Submitted --> Submitted: re-upload
    Submitted --> Approved: client approves / auto after 5 days
    Funded --> Disputed
    Submitted --> Disputed
    Disputed --> Approved: admin → designer
    Disputed --> Refunded: admin → client
    Approved --> [*]
    Refunded --> [*]
```

- **Submit:** the original goes to the private bucket. A downscaled (≤ 1200px, JPEG q60) copy with a diagonal `PREVIEW - PLATFORM ESCROW` grid goes to the public bucket. Non-image files (PDF, DXF patterns…) get a placeholder card.
- **Approve:** the commission is kept, the net amount is credited to `AvailableBalance`, and ledger rows (`EscrowRelease`, `CommissionFee`) are written. A clean thumbnail becomes a **Verified Work** portfolio item, `CompletedOrdersCount` and `SkillScore` go up, and the order becomes `Completed`.
- **Original file:** available to the client only after approval, as a 15-minute **presigned URL**. The designer and admin (for disputes) can always open it.
- **Auto-release:** an hourly Hangfire job approves `Submitted` contracts whose `AutoReleaseAt` (submit + 5 days) has passed.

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
# Unit tests: Anti-Leak, commission, escrow state machine, proposal limits, mutes, watermark, AI fallback
cd backend && dotnet test

# End-to-end against a running API (Development mode): 29 checks, safe to re-run
node scripts/e2e-smoke.mjs              # or: node scripts/e2e-smoke.mjs http://localhost:5000
```

The E2E script walks the full happy path: OTP sign-up → AI TZ → order with Top boost → proposals (PRO first) → blocked phone and Telegram messages → escrow funding → watermarked submit → approval with a 5% commission → designer balance → Verified Work → presigned original. It then runs a dispute that the admin refunds, and checks the admin finance stats.

## Troubleshooting

| Symptom | Fix |
|---|---|
| `password authentication failed for user "postgres"` | A local PostgreSQL already uses port 5432. Set `POSTGRES_PORT=5433` in `.env`, run `docker compose up -d`, and start the API with the environment variable `ConnectionStrings__Postgres` set to `Host=localhost;Port=5433;Database=fashion_mvp_db;Username=postgres;Password=postgres123`. |
| `pull access denied for minio/minio` | MinIO no longer publishes community images on Docker Hub. The compose file defaults to `cgr.dev/chainguard/minio:latest`. Override it with `MINIO_IMAGE=` in `.env` if needed. |
| Previews show stripes instead of text | The host has no fonts installed (slim Linux images). Install a font package such as `fonts-dejavu-core`. |
| `localhost:5000` refused from Node or a browser | The API listens on `http://*:5000` (IPv4 and IPv6). Make sure nothing else is using port 5000. |

## Roadmap

- [x] Infrastructure (Docker Compose), sandbox adapters (Payme/Click, SMS, AI)
- [x] Backend: auth, portfolio + AI tags, orders + AI TZ, proposals, Anti-Leak chat, escrow + watermark, commission, PRO/boosts, disputes, Hangfire jobs, seed data
- [x] Unit tests and E2E smoke test
- [ ] **Web** (Next.js 15): login with demo buttons, client cabinet (AI TZ, Top checkbox, proposals, payment modal, chat, approve/dispute), public designer portfolio, admin panel
- [ ] **Mobile** (Flutter): order feed, proposals, chat with Anti-Leak banner, work upload, portfolio, PRO/boost purchase
- [ ] Production: Payme Merchant API (JSON-RPC) and Click SHOP-API callbacks, split payments, refresh tokens, rate limiting, Dockerfile for the API

## Notes and licenses

- Third-party licenses: **SixLabors.ImageSharp** uses the Six Labors Split License (free for open source and for companies under USD 1M annual revenue). **MinIO** is AGPLv3. **MediatR** is pinned to 12.x (Apache-2.0).
- When Claude declines a request or the API fails, the AI module falls back to keyword rules, so the platform never blocks on AI.
- Personal data stays in the deployment's own PostgreSQL and MinIO. For production, host them in Uzbekistan as required by the *Law on Personal Data* (see the TZ in `docs/`).
