# MASTER TEXNIK VAZIFA (TZ) & CLAUDE CODE EXECUTION PROMPT
**Loyiha:** Moda dizaynerlari va buyurtmachilar uchun kafolatli frilans platformasi (MVP)
**Sprint muddati:** 7 soat (Bitta noutbukda Docker Compose + Local Dev)
**Texnologik stek:**
- **Backend:** ASP.NET Core (.NET 10 LTS), EF Core, SignalR, Hangfire, PostgreSQL 16, Redis 7, MinIO
- **Web (Buyurtmachi & Admin):** Next.js 15 (App Router, TypeScript, Tailwind CSS, Shadcn UI)
- **Mobile (Dizayner):** Flutter 3.x (Dart, Riverpod/BLoC, Dio, SignalR Client)

---

## 0. CLAUDE CODE UCHUN QAT'IY KO‘RSATMALAR (EXECUTION RULES)
> **AI Agent (Claude Code) ushbu hujjatni o‘qib quyidagi tartibda loyihani bosqichma-bosqich yaratsin:**
> 1. **Avval infratuzilma:** Loyiha ildizida `docker-compose.yml` (PostgreSQL 16, Redis 7, MinIO) va `.env` fayllarini yarat.
> 2. **Mock/Sandbox integratsiyalar:** Dedlayn 7 soat bo‘lgani uchun **Payme/Click**, **SMS OTP** va **AI API** uchun `Adapter Pattern` asosida tayyor **Sandbox/Mock** realizatsiyalarni yoz (real API kalit kiritilsa darhol ishlaydigan, kiritilmasa `12345` OTP va 1-klik Payme/Click simulyatsiyasi bilan ishlaydigan qilib).
> 3. **To‘liq ishlaydigan yadro (Happy Path):** Ro‘yxatdan o‘tish → Portfolio yuklash → Buyurtma yaratish (Top boost bilan) → Ariza yuborish → Anti-Leak chat → Escrow to‘lov → Watermark bilan fayl topshirish → Tasdiqlash (5%/10% komissiya ushlash + Verified Skill qo‘shish) → Admin panelda nizo yechish.
> 4. **Seed Data:** Ilova birinchi marta ishga tushganda avtomatik ravishda bazaga 1 ta Admin, 2 ta Dizayner (biri PRO), 2 ta Buyurtmachi va 3 ta tayyor buyurtma (`DatabaseSeeder`) qo‘shilsin.

---

## 1. LOYIHA KONSEPSIYASI VA MONETIZATSIYA (MVP)

### 1.1. Hal qilinadigan 4 ta asosiy muammo:
1. **Kafolatli to‘lov (Escrow):** Buyurtmachi pulni platformaga to‘laydi (muzlatiladi), dizayner ishni topshiradi (suv belgisi bilan), mijoz tasdiqlagandan keyingina pul dizayner balansiga o‘tadi.
2. **Kontakt olib ketishni to‘sish (Anti-Leak Chat):** Mijoz va dizayner faqat ilova ichidagi chatda yozishadi. Telefon raqami (`+998...`, `90...`), Telegram/Instagram (`@user`, `t.me/`), havola va karta raqamlarini yozish real vaqtda bloklanadi.
3. **Tasdiqlangan amaliy ko‘nikmalar (Verified Work):** Platformada muvaffaqiyatli yakunlangan har bir buyurtma dizayner profiliga **"Tasdiqlangan amaliy ish"** belgisi bilan avtomatik qo‘shiladi va uning ko‘nikmalar reytingini oshiradi.
4. **AI yordamchi:** Rasm yuklanganda avtomatik teglar (`#lekala`, `#eskiz`, `#3d`) berish va mijoz yozgan oddiy matndan tuzilgan TZ generatsiya qilish.

### 1.2. Monetizatsiya qoidalari (Kodda aniq hisoblanishi shart):
| Daromad turi | To‘lovchi | Tarif / Foiz | Texnik qoida |
| :--- | :--- | :--- | :--- |
| **1. Bitim komissiyasi** | Dizayner | **10%** (Oddiy)<br>**5%** (PRO) | Bitim tasdiqlanganda: `Commission = Total * Rate`, `DesignerNet = Total - Commission`. |
| **2. PRO-akkaunt** | Dizayner | **49 000 so‘m / oy** | `IsPro = true`, `ProExpiresAt = UtcNow + 30 days`. Oylik ariza limiti olinadi, arizalarda tepada turadi, komissiya 5% bo‘ladi. |
| **3. Top buyurtma (Reklama)** | Buyurtmachi | **29 000 so‘m / 7 kun** | `Order.IsUrgentTop = true`. Buyurtmalar lentasida eng tepada "SHOSHILINCH" nishoni bilan chiqadi. |
| **4. Dizayner Boost (Reklama)** | Dizayner | **25 000 so‘m / 7 kun** | `DesignerProfile.IsPromoted = true`. Katalog va bosh sahifada eng tepada chiqadi. |

---

## 2. MONOREPO TUZILMASI VA DOCKER INFRASTRUKTURA

Loyiha quyidagi papkalar tuzilmasida yaratilsin:
```text
fashion-freelance-mvp/
├── docker-compose.yml                  # PostgreSQL 16, Redis 7, MinIO
├── .env.example
├── README.md                           # Ishga tushirish yo'riqnomasi
├── backend/                            # ASP.NET Core (.NET 10)
│   └── src/
│       ├── Host.Api/                   # Program.cs, Controllers, SignalR Hubs, SeedData
│       ├── Modules/
│       │   ├── Identity/               # SMS OTP Auth, JWT, Roles (Designer, Client, Admin)
│       │   ├── Portfolio/              # Amaliy ishlar, AI teglar, VerifiedWork
│       │   ├── Jobs/                   # Orders, AI TZ generator, Proposals, Top Boost
│       │   ├── Chat/                   # SignalR ChatHub + AntiLeakService
│       │   ├── Contracts/              # Escrow State Machine, WatermarkService, Disputes
│       │   ├── Billing/                # MockPaymeClickAdapter, Komissiya, PRO obuna
│       │   └── AiAssistant/            # Vision & Text AI Adapter (Fallback bilan)
│       └── Shared/                     # BaseEntity, Result<T>, MediatR Domain Events
├── web/                                # Next.js 15 (TypeScript, Tailwind CSS)
│   └── src/app/
│       ├── login/                      # Telefon + SMS kirish
│       ├── client/                     # Buyurtmachi kabineti (TZ yaratish, Escrow, Chat)
│       ├── designers/[id]/             # Dizaynerning ommaviy amaliy portfoliosi
│       └── admin/                      # Admin Panel (Nizolar, Komissiya statistikasi)
└── mobile/                             # Flutter 3.x (Dizaynerlar ilovasi)
    └── lib/
        ├── core/                       # API Client (Dio), SignalR, AuthStorage
        └── features/                   # Auth, OrdersFeed, Chat, Contracts, Portfolio, Billing
```

### 2.1. `docker-compose.yml` spetsifikatsiyasi (Noutbuk uchun optimallashgan):
- **postgres:** `postgres:16-alpine`, port `5432`, db `fashion_mvp_db`, user `postgres`, pass `postgres123`.
- **redis:** `redis:7-alpine`, port `6379`.
- **minio:** `minio/minio:latest`, API port `9000`, Console port `9001`, user `minioadmin`, pass `minioadmin123`. Backend start bo‘lganda `public-previews` (public read) va `private-deliverables` (private) bucket'larini avtomatik yaratsin.

---

## 3. KRUCHTEN 4+1 ARXITEKTURA SPETSIFIKATSIYASI

### 3.1. +1 Scenarios (Asosiy oqimlar)
- **S1 (Auth & Portfolio):** Telefon raqam kiritiladi → SMS kod (`12345` dev rejimda) → Rol tanlanadi → Dizayner rasm yuklaydi → AI teglar qo‘shadi (`#eskiz`, `#lekala`).
- **S2 (Buyurtma & Top Reklama):** Buyurtmachi Web'da matn yozadi → `POST /api/orders/generate-tz` tuzilgan talablarni qaytaradi → Buyurtmachi "Shoshilinch/Top" tanlab Payme/Click simulyatsiyasi orqali to‘laydi → Buyurtma ro‘yxat boshiga chiqadi.
- **S3 (Ariza):** Dizayner Flutter ilovada buyurtmaga narx va muddat yozib ariza yuboradi (Oddiy foydalanuvchida oyiga max 5 ta limit, PRO da cheksiz).
- **S4 (Anti-Leak Chat):** SignalR chatda xabar yuboriladi. Agar xabarda `+998`, `901234567`, `@username`, `t.me`, `8600`, `9860` bo‘lsa, xabar rad etiladi, `ViolationCount` oshadi va foydalanuvchiga ogohlantirish qaytadi. 3-urinishda chat 24 soatga bloklanadi.
- **S5 (Escrow & Watermark & Komissiya):**
  1. Mijoz arizani qabul qiladi → `Contract` (`AwaitingFunding`) yaratiladi.
  2. Mijoz Payme/Click sandbox orqali to‘laydi → `Status = Funded`.
  3. Dizayner tayyor faylni yuklaydi → Backend rasm ustiga diagonal *"PREVIEW - ESCROW"* suv belgisi (Watermark) chizadi → `Status = Submitted`.
  4. Mijoz **"Tasdiqlash"** tugmasini bosadi → `Status = Approved`, 5% yoki 10% komissiya ushlanadi, qolgan pul `DesignerProfile.AvailableBalance` ga qo‘shiladi, asl fayl havolasi ochiladi va `PortfolioItems` ga `IsVerifiedWork = true` bilan yangi ish qo‘shiladi.
- **S6 (Dispute):** Mijoz ishni qabul qilmay nizo ochadi (`Status = Disputed`) → Admin Web panelda chat va fayllarni ko‘rib, pulni dizaynerga o‘tkazadi (`Approved`) yoki mijozga qaytaradi (`Refunded`).

### 3.2. Logical View (PostgreSQL EF Core Modellari)
1. **`User`**: `Id` (Guid), `PhoneNumber` (string, unique), `FullName` (string), `Role` (Enum: `Designer`, `Client`, `Admin`), `ViolationCount` (int), `IsChatMutedUntil` (DateTime?).
2. **`DesignerProfile`**: `UserId` (Guid, PK/FK), `Specialization` (string), `City` (string), `Bio` (string), `IsPro` (bool), `ProExpiresAt` (DateTime?), `IsPromoted` (bool), `PromotedUntil` (DateTime?), `MonthlyProposalsUsed` (int), `CompletedOrdersCount` (int), `AvailableBalance` (decimal).
3. **`PortfolioItem`**: `Id` (Guid), `DesignerId` (Guid), `Title` (string), `Description` (string), `ImageUrl` (string), `AiTags` (List<string> / jsonb), `IsVerifiedWork` (bool), `SourceContractId` (Guid?), `CreatedAt` (DateTime).
4. **`Order`**: `Id` (Guid), `ClientId` (Guid), `Title` (string), `RawDescription` (string), `StructuredTzJson` (string/jsonb), `BudgetAmount` (decimal), `DeadlineDays` (int), `IsUrgentTop` (bool), `UrgentUntil` (DateTime?), `Status` (Enum: `Open`, `InProgress`, `Completed`, `Cancelled`), `CreatedAt` (DateTime).
5. **`Proposal`**: `Id` (Guid), `OrderId` (Guid), `DesignerId` (Guid), `ProposedPrice` (decimal), `ProposedDays` (int), `CoverLetter` (string), `IsProPriority` (bool), `Status` (Enum: `Pending`, `Accepted`, `Rejected`).
6. **`Contract`**: `Id` (Guid), `OrderId` (Guid), `ProposalId` (Guid), `ClientId` (Guid), `DesignerId` (Guid), `TotalAmount` (decimal), `CommissionPercent` (decimal), `CommissionAmount` (decimal), `DesignerNetAmount` (decimal), `Status` (Enum: `AwaitingFunding`, `Funded`, `Submitted`, `Approved`, `Disputed`, `Refunded`), `WatermarkedPreviewUrl` (string?), `OriginalDeliverableUrl` (string?), `SubmittedAt` (DateTime?), `AutoReleaseAt` (DateTime?).
7. **`ChatMessage`**: `Id` (Guid), `OrderId` (Guid), `SenderId` (Guid), `ReceiverId` (Guid), `Content` (string), `IsBlocked` (bool), `BlockReason` (string?), `SentAt` (DateTime).
8. **`Transaction`**: `Id` (Guid), `UserId` (Guid), `ContractId` (Guid?), `Type` (Enum: `EscrowDeposit`, `EscrowRelease`, `CommissionFee`, `ProSubscription`, `TopOrderBoost`, `DesignerBoost`, `Withdrawal`), `Provider` (string: `PaymeSandbox` / `ClickSandbox`), `Amount` (decimal), `CreatedAt` (DateTime).
9. **`Dispute`**: `Id` (Guid), `ContractId` (Guid), `OpenedByUserId` (Guid), `Reason` (string), `Status` (Enum: `Open`, `ResolvedForDesigner`, `ResolvedForClient`), `AdminNote` (string?).

### 3.3. Process View (Backend xizmatlari)
- **SignalR `/hubs/chat`:** Har bir xabarni `AntiLeakFilter` orqali tekshiradi (Regex: O‘zbekiston telefon raqamlari, `@` belgisi, `http/t.me`, 16 xonali karta raqamlari). Bloklangan xabarlar ham bazaga `IsBlocked = true` bo‘lib tushadi (Admin ko‘rishi uchun).
- **Watermark xizmati (`System.Drawing` / `SixLabors.ImageSharp`):** `Contracts/{id}/submit` chaqirilganda rasm ustiga yarim shaffof *"PREVIEW - PLATFORM ESCROW"* matni yozilib `public-previews` ga saqlanadi, asl fayl esa `private-deliverables` ga saqlanadi va faqat `Status == Approved` bo‘lganda API orqali qaytariladi.
- **Hangfire:** Har soatda `AutoReleaseAt <= DateTime.UtcNow` bo‘lgan `Submitted` bitimlarni avtomatik `Approved` qiluvchi background job.

### 3.4. Development View (Design Patternlar va API)
- **Patternlar:**
  - `IPaymentGateway` (**Adapter**): `PaymeSandboxAdapter` va `ClickSandboxAdapter`.
  - `ICommissionStrategy` (**Strategy**): `StandardCommission` (10%) va `ProCommission` (5%).
  - `ContractApprovedEvent` (**Observer / MediatR**): Balansni to‘ldirish + `PortfolioItem` (`IsVerifiedWork = true`) yaratish + `CompletedOrdersCount++`.
- **CORS:** `localhost:3000` (Next.js) va barcha mobil/local portlar uchun ochiq (`AllowAnyHeader`, `AllowAnyMethod`, `AllowCredentials` SignalR uchun).

### 3.5. Physical View (Local Noutbuk Deployment)
- Infratuzilma (`PostgreSQL`, `Redis`, `MinIO`) Docker Compose'da ishlaydi.
- Backend (`http://localhost:5000`, Swagger: `/swagger`), Web (`http://localhost:3000`) va Flutter Mobile (`http://10.0.2.2:5000` Android emulator uchun) mahalliy muhitda ishga tushiriladi.

---

## 4. FRONTEND TALABLARI (TEZ VA ZAMONAVIY UI)

### 4.1. Web Ilova (Next.js 15 + Tailwind CSS)
1. **Login sahifasi (`/login`):** Telefon raqam va `12345` SMS kod bilan kirish (tezkor demo uchun 1-klik "Buyurtmachi sifatida kirish", "Dizayner sifatida kirish", "Admin sifatida kirish" tugmalari ham bo‘lsin).
2. **Buyurtmachi kabineti (`/client`):**
   - Yangi buyurtma yaratish formasi + **"AI bilan TZ tuzish"** tugmasi + **"Shoshilinch/Top qilish (29 000 so‘m)"** checkbox.
   - Buyurtmalar va kelgan arizalar ro‘yxati (PRO dizaynerlar arizasi yulduzcha bilan tepada).
   - Bitim oynasi: Payme/Click sandbox to‘lov modali, real-time SignalR chat (Anti-Leak ogohlantirishi bilan), suv belgili rasmni ko‘rish, **"Qabul qilish va pulni o‘tkazish"** hamda **"Nizo ochish"** tugmalari.
3. **Admin Panel (`/admin`):**
   - Umumiy moliya kartalari (Jami Escrow aylanmasi, Platforma komissiya daromadi, PRO va Reklama tushumlari).
   - Nizolar ro‘yxati va "Dizaynerga o‘tkazish" / "Mijozga qaytarish" tugmalari.
   - Anti-Leak bloklangan xabarlar jurnali.

### 4.2. Mobil Ilova (Flutter 3.x)
1. **Kirish ekrani:** Telefon + SMS kod (va tezkor demo kirish tugmalari).
2. **Buyurtmalar lentasi (Feed):** Top/Shoshilinch buyurtmalar tepada ajralib turadi. Buyurtma ichida narx va muddat kiritib ariza yuborish.
3. **Chat va Bitim ekrani:** Real-time xabar almashish, kontakt yozilganda qizil ogohlantirish banneri, bitim `Funded` bo‘lganda tayyor rasmni yuklash tugmasi.
4. **Portfolio va Profil ekrani:** Amaliy ishlar galereyasi (AI teglar va **"Tasdiqlangan ish"** yashil nishoni bilan), bajarilgan buyurtmalar soni, joriy balans, **"PRO-akkauntga o‘tish (49 000 so‘m)"** va **"Profilni Topga chiqarish (25 000 so‘m)"** tugmalari.

---

## 5. CLAUDE CODE UCHUN BOSQICHMA-BOSQICH ISH REJASI
1. **1-qadam:** `docker-compose.yml` yaratish va `docker compose up -d` orqali Postgres, Redis, MinIO'ni ishga tushirish.
2. **2-qadam:** `.NET 10` Backend loyihasini yaratish, EF Core migratsiyalari, `DatabaseSeeder`, `AntiLeakService`, `ImageSharp` Watermark, `SignalR` va barcha REST endpointlarni yozish.
3. **3-qadam:** `Next.js` Web ilovasini yaratish (Buyurtmachi kabineti, Escrow to‘lov modali, Chat va Admin panel).
4. **4-qadam:** `Flutter` mobil ilovasini yaratish (Buyurtmalar lentasi, Ariza yuborish, Chat, Portfolio va PRO/Boost to‘lovlari).
5. **5-qadam:** To‘liq E2E test: Buyurtma → Ariza → Anti-Leak blok → Escrow to‘lov → Watermark yuklash → Tasdiqlash → 5%/10% komissiya va Verified Skill natijasini tekshirish.
