<div align="center">

# Fashire

**Moda sanoati uchun kafolatli (escrow) frilans platformasi: markazida modaga xos sun'iy intellekt.**

*An escrow-protected freelance marketplace for the fashion industry.*

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-SignalR_·_Hangfire-512BD4)
![PostgreSQL 16](https://img.shields.io/badge/PostgreSQL-16-4169E1?logo=postgresql&logoColor=white)
![Redis 7](https://img.shields.io/badge/Redis-7-DC382D?logo=redis&logoColor=white)
![Next.js 15](https://img.shields.io/badge/Next.js-15-000000?logo=nextdotjs&logoColor=white)
![Claude](https://img.shields.io/badge/AI-Claude_(structured_outputs_+_vision)-D97757)

</div>

---

Buyurtmachilar (tikuv fabrikalari, kiyim brendlari, do'konlar) buyurtma joylaydi. Dizaynerlar (konstruktorlar, eskizchilar, 3D modelerlar, tech pack mutaxassislari) ariza yuboradi, chatda yozishadi va ishni topshiradi. Pul buyurtmachi ishni qabul qilmaguncha **escrow**da turadi. Har bir yakunlangan bitim dizaynerning ommaviy portfoliosiga **platformada tasdiqlangan ish** bo'lib qo'shiladi.

Shu marketpleys yadrosi ustiga Fashire faqat modada ma'noga ega bo'lgan AI qo'shadi. Bir gaplik so'rovni **tech pack qoralamasi**ga aylantiradi, dizaynerning portfolio rasmlaridan uning **uslubini** aniqlaydi, har bir buyurtmani haqiqiy ishlari unga eng mos keladigan dizaynerlar bilan **moslashtiradi** va boshqa dizaynerdan **ko'chirilgan**ga o'xshagan topshiriqlarni belgilaydi.

| Bozordagi muammo | Fashire uni qanday hal qiladi |
|---|---|
| Buyurtmachi va frilanser bir-biriga pul masalasida ishonmaydi | **Escrow.** Buyurtmachi platformaga to'laydi (Payme / Click). Dizayner ishni topshiradi, buyurtmachi esa faqat **suv belgili, past sifatli preview**ni ko'radi. Pul tasdiqlangach o'tkaziladi yoki buyurtmachi javob bermasa, 5 kundan keyin avtomatik o'tadi. |
| Kontaktlar platformadan tashqariga chiqib ketadi va platforma bitimni yo'qotadi | **Anti-Leak chat.** Telefon raqamlari, `@username`lar, havolalar, e-mail, karta raqamlari va hatto so'z bilan yozilgan raqamlar real vaqtda bloklanadi. Uchinchi qoidabuzarlikda yuboruvchi 24 soatga bloklanadi. |
| Portfoliolarga ishonib bo'lmaydi | **Tasdiqlangan ish (Verified Work).** Har bir tasdiqlangan bitim dizayner portfoliosiga platforma tasdiqlagan ish sifatida qo'shiladi va ko'nikma reytingini oshiradi. |
| Buyurtmachi tushunarli TZ yoza olmaydi | **AI tech pack.** Oddiy matn (va ixtiyoriy eskiz yoki foto) narx taxmini va hali yetishmayotgan ma'lumotlar ro'yxati bilan tuzilgan moda tech packiga aylanadi. |
| Kerakli mutaxassisni topish kunlab yozishmani talab qiladi | **AI dizayner moslashtirish.** Buyurtmaning tech packi har bir dizaynerning haqiqiy portfoliosi bilan solishtiriladi, AI esa sabablari bilan top 3 ni tanlaydi. |
| Dizayn va lekalalar ko'chiriladi | **Originallik tekshiruvi.** Har bir topshirilgan ishning perceptual hashi platformadagi boshqa dizaynerlarning barcha ishlari bilan solishtiriladi. |

> [!NOTE]
> **Loyiha holati.** **Backend** MVP doirasida **to'liq tayyor** va **99 ta unit test** hamda **53 ta tekshiruvdan iborat end-to-end to'plam** (REST va haqiqiy SignalR klient) bilan qoplangan. **Next.js veb ilova** buyurtmachi oqimi, AI moslashtirish, dizayner profillari, escrow bitimlar, chat va admin panelni (moliya, nizolar, Anti-Leak jurnali) qamraydi; interfeys o'zbek, rus va ingliz tillarida. Flutter dizayner ilovasi keyingi bosqich ([Rivojlanish rejasi](#rivojlanish-rejasi-va-cheklovlar)ga qarang).

## Mundarija

1. [Hakaton demo (60 soniya)](#hakaton-demo-60-soniya)
2. [Asosiy imkoniyatlar](#asosiy-imkoniyatlar)
3. [Arxitektura](#arxitektura)
4. [AI quyi tizimi](#ai-quyi-tizimi)
5. [Texnologiyalar steki](#texnologiyalar-steki)
6. [Ishga tushirish](#ishga-tushirish)
7. [Demo akkauntlar](#demo-akkauntlar)
8. [Konfiguratsiya](#konfiguratsiya)
9. [API tavsifi](#api-tavsifi)
10. [Real vaqt hodisalari (SignalR)](#real-vaqt-hodisalari-signalr)
11. [Biznes qoidalari](#biznes-qoidalari)
12. [Testlash va tekshiruv](#testlash-va-tekshiruv)
13. [Xavfsizlik va maxfiylik](#xavfsizlik-va-maxfiylik)
14. [Repozitoriy tuzilishi](#repozitoriy-tuzilishi)
15. [Muammolarni hal qilish](#muammolarni-hal-qilish)
16. [Rivojlanish rejasi va cheklovlar](#rivojlanish-rejasi-va-cheklovlar)
17. [Uchinchi tomon litsenziyalari](#uchinchi-tomon-litsenziyalari)

---

## Hakaton demo (60 soniya)

Pitch oqimi **API kalitisiz** to'liq ishlaydi. Har bir AI funksiyasining deterministik zaxira rejimi bor, shuning uchun demo internetga bog'liq emas.

```bash
docker compose up -d                                  # PostgreSQL, Redis, MinIO
cd backend && dotnet run --project src/Host.Api       # migratsiyalar va demo ma'lumotlar avtomatik qo'llanadi
```

Ikkinchi terminalda:

```bash
cd scripts && npm install && node e2e-smoke.mjs --demo
```

**Ssenariy:**

1. Buyurtmachi ("Ipak Yo'li" tikuv fabrikasi) bitta gap yozadi:
   *"Ayollar uchun kuzgi palto, oversize siluet, 42–52 o'lchamlar, 50 dona partiya. Lekala va gradatsiya kerak, texnologik karta bilan."*
2. `POST /api/orders/generate-tz` **tech pack qoralamasi**ni qaytaradi: kiyim turi, siluet, o'lchamlar oralig'i, partiya hajmi, kerakli ishlar, murakkablik, O'zbekiston bozori uchun narx taxmini va dizayner hali aniqlashtirishi kerak bo'lgan bandlar. Referens eskiz yoki foto ham biriktirish mumkin.
3. Buyurtma yaratiladi. `GET /api/orders/{id}/matches` **eng mos 3 dizayner**ni qaytaradi: har biri 0–100 ball, o'zbekcha sabab, mos ko'nikmalar va ish rasmlari bilan.
4. Birinchi o'rindagi dizayner profilida **AI uslub xulosasi** ko'rinadi: uslub kalit so'zlari, kiyim turlari va texnikalar.
5. To'liq E2E'da dizayner boshqa dizaynerning ishini nusxalab topshiradi. Shunda buyurtmachi va admin **"nusxa bo'lishi mumkin" ogohlantirishi**ni ko'radi.

<details>
<summary><b>Haqiqiy konsol natijasi</b> (zaxira rejim, ushbu README tekshirilayotganda yozib olingan)</summary>

```text
2) AI tech pack qoralamasi (keyword-fallback):
   Kiyim:        ayollar paltosi · ayollar · siluet: oversize
   O'lchamlar:   42–52 · partiya: 50 dona
   Kerakli ish:  lekala, gradatsiya, texnologik-karta
   Murakkablik:  Murakkab — Palto murakkab konstruksiyali kiyim, 42–52 o'lchamlarga gradatsiya, 50 dona partiya uchun texnologik aniqlik kerak.
   Narx taxmini: 2 550 000 so'm – 4 150 000 so'm
   Aniqlashtirish kerak: Mato tanlanmagan; O'lchamlar jadvali (tabel mer) berilmagan; Konstruktiv detallar (yoqa, yeng, cho'ntak, zastyojka) ko'rsatilmagan

4) AI eng mos 3 dizaynerni tanladi (12 ms, keyword-fallback):

   1. Nodira Yusupova   █████████░ 92/100
      Portfolioda 3 ta "ayollar paltosi"ga yaqin ishi bor; lekala, gradatsiya, texnologik-karta bo'yicha 4 ta ishi,
      2 tasi platformada tasdiqlangan; uslubi: tashqi kiyim estetikasi, minimalizm, klassik; mijozlar bahosi 4.9/5 —
      siz so'ragan ayollar paltosi uchun mos tajriba.
      Mos ko'nikmalar: lekala, gradatsiya, texnologik-karta, #ayollar, #ustki-kiyim, palto · 3 ta ish rasmi

   2. Shahlo Ergasheva   █████░░░░░ 51/100
   3. Bekzod Nazarov     █████░░░░░ 50/100
```

</details>

### Nega bu funksiyalarni Excel yoki Telegram bilan qilib bo'lmaydi

| AI funksiyasi | Nima qiladi | Nega Excel/Telegram'da bo'lmaydi |
|---|---|---|
| **Tech pack qoralamasi** | Oddiy matn (va referens rasm) → kiyim turi, siluet, matolar, o'lchamlar, partiya, konstruktiv detallar, kerakli ishlar, murakkablik, narx taxmini, yetishmayotgan ma'lumotlar | Telegram'da mijoz "palto kerak" deb yozadi va dizayner 10 ta savol beradi. Bu yerda AI moda tilida tuzilgan TZ beradi va hech narsani o'ylab topmasdan nimasi yetishmasligini aytadi. |
| **Uslub profili (Vision AI)** | Har bir portfolio rasmidan ish turi, kiyim turi, siluet, uslub va texnikalarni aniqlaydi; dizayner bo'yicha xulosa chiqaradi (tasdiqlangan ishlar 2× og'irlikda) | Excel'da dizaynerning "uslubi" yo'q, faqat o'zi yozgan so'zlar bor. Bu yerda uslub uning haqiqiy ishlaridan va platformada tasdiqlangan buyurtmalaridan olinadi. |
| **Dizayner moslashtirish** | Buyurtmaning tech packini har bir dizaynerning haqiqiy portfoliosi bilan solishtiradi; AI top 3 ni sabablari bilan tanlaydi | Telegram kanalida eng baland ovozli dizayner yutadi. Bu yerda aynan shu kiyim turi va ish turi bo'yicha isbotlangan tajriba yutadi. |
| **Originallik tekshiruvi** | Topshirilgan rasmning perceptual hashini platformadagi boshqa dizaynerlarning barcha ishlari bilan solishtiradi (o'lcham o'zgarsa yoki suv belgisi qo'yilsa ham taniydi) | Nusxa ko'chirilgan lekala yoki eskizni minglab ishlar orasidan ko'z bilan topib bo'lmaydi. Bu yerda pul o'tkazilishidan oldin avtomatik ogohlantirish chiqadi. |

**API kalitisiz (zaxira rejim)** tech pack, uslub profillari va moslashtirish kalit so'z va qoidalar bilan ishlaydi. Referens rasmlar va portfolio rasmlari saqlanadi, lekin ularning **vizual mazmuni tahlil qilinmaydi**: faqat sarlavha va tavsif matni ishlatiladi. Originallik tekshiruvi AI'ga umuman bog'liq emas va har doim ishlaydi.

---

## Asosiy imkoniyatlar

### Marketpleys yadrosi

- **Telefon + SMS OTP orqali kirish**: Eskiz.uz adapteri yoki sandbox kodi `12345`. JWT access tokenlar va har safar almashtiriladigan, bir martalik refresh tokenlar.
- **Buyurtmalar va arizalar.** Pullik **Top / SHOSHILINCH** joylashuvli buyurtmalar lentasi (7 yoki 14 kun). PRO dizaynerlarning arizalari birinchi ko'rsatiladi. Bepul tarifda oyiga 5 ta ariza.
- **Escrow bitimlar** aniq holat mashinasi (state machine) asosida: to'lov → topshirish → suv belgili preview → tasdiqlash / avtomatik o'tkazish / nizo.
- **Suv belgili previewlar.** Asl fayllar yopiq bucketda saqlanadi. Buyurtmachi tasdiqlagunga qadar diagonal `PREVIEW - PLATFORM ESCROW` to'rli, ≤ 1200 px, JPEG q60 nusxani ko'radi. Tasdiqlangach asl fayl 15 daqiqalik presigned URL orqali ochiladi.
- **Komissiya strategiyalari**: bepul tarifda 10%, PRO uchun 5%, pul o'tkaziladigan paytda qayta hisoblanadi. Tranzaksiyalar jurnali (`EscrowDeposit`, `EscrowRelease`, `CommissionFee`, …) admin moliya panelining asosi.
- **Tasdiqlangan ish.** Har bir tasdiqlangan bitim toza miniatyurali portfolio ishiga aylanadi va dizaynerning ko'nikma balliga qo'shiladi.
- **Anti-Leak chat** SignalR orqali (REST zaxira yo'li bilan), bloklangan xabarlarning admin jurnali va avtomatik 24 soatlik bloklash.
- **Nizolar.** Admin bitimni, butun chatni (bloklangan xabarlar bilan), asl faylni va originallik ogohlantirishini ko'radi, so'ng pulni dizaynerga o'tkazadi yoki mijozga qaytaradi.
- **To'lovlar**: **Payme Merchant API** (JSON-RPC) va **Click SHOP-API** callbacklari, idempotent va IP allow-list bilan himoyalangan, hamda bir klikli sandbox adapterlar.
- **Monetizatsiya**: PRO obuna, Top buyurtmalar va dizayner boostlari; muddati tugashi fon job orqali boshqariladi.

### Moda AI (hakaton doirasi)

| Funksiya | Endpoint / ishga tushish | Claude rejimi | Zaxira rejim |
|---|---|---|---|
| **Tech pack qoralamasi** | `POST /api/orders/generate-tz` (matn + ixtiyoriy base64 rasm) | Qat'iy JSON sxema bo'yicha structured output; vision referens rasmni o'qiydi | Ko'p tilli kalit so'z qoidalari (o'zbek / rus / ingliz) va o'lcham, miqdor, mato tarkibi uchun regexlar |
| **Uslub profili** | Portfolio yuklash → Hangfire job | Vision: ish turi, kiyim, siluet, 3–6 uslub kalit so'zi, texnikalar | Sarlavha, tavsif va teglardan chiqariladi |
| **Dizayner uslub xulosasi** | `GET /api/designers/{id}` | Har bir ish profillaridan yig'iladi, tasdiqlangan ishlar 2× og'irlikda | Xuddi shu yig'ish |
| **Dizayner moslashtirish** | `GET /api/orders/{id}/matches` | Deterministik saralash → Claude top 10 ni qayta saralaydi → sabablari bilan top 3 | Deterministik saralash → shablon sabablar bilan top 3 |
| **Originallik tekshiruvi** | Ish topshirish → Hangfire job | AI emas: 64-bitli perceptual hash (dHash) | Xuddi shunday |

---

## Arxitektura

### Tizim konteksti

```mermaid
flowchart LR
    subgraph Clients
        W["Next.js web<br/>(buyurtmachilar, dizaynerlar)"]
        M["Flutter ilova<br/>(dizaynerlar, rejada)"]
        S["E2E skriptlar<br/>(Node + SignalR)"]
    end
    W & M & S -->|REST + JWT| API
    W & M & S -->|"SignalR /hubs/chat"| API
    subgraph API["Host.Api (ASP.NET Core, .NET 10)"]
        direction TB
        CTRL[Controllers · ChatHub · Swagger]
        MOD["Modullar<br/>Identity · Portfolio · Jobs · Contracts<br/>Chat · Billing · AiAssistant"]
        HF[Hangfire server]
        CTRL --> MOD
        HF --> MOD
    end
    API --> PG[("PostgreSQL 16<br/>ma'lumotlar + Hangfire")]
    API --> RD[("Redis 7<br/>OTP · refresh tokenlar<br/>SignalR backplane · presence")]
    API --> S3[("MinIO (S3)<br/>public-previews<br/>private-deliverables")]
    API -.-> EXT["Payme · Click<br/>Eskiz.uz SMS<br/>Claude API"]
```

### Modulli monolit

Backend **modulli monolit**: bitta deploy qilinadigan birlik, har bir biznes imkoniyati alohida loyihada. Modul o'z entitylari, EF Core konfiguratsiyalari, servislari va hodisa handlerlariga egalik qiladi. Modullar faqat bazaviy `DbContext`ga (`db.Set<T>()`) bog'liq. `Host.Api` aniq `AppDbContext`ni barcha modul assemblylarining konfiguratsiyalarini qo'llab quradi. Natijada bitta PostgreSQL unit of work bor (taqsimlangan tranzaksiyalarsiz), modul chegaralari esa loyihalar grafida aniq ko'rinadi.

| Modul | Nimaga egalik qiladi | Muhim turlar |
|---|---|---|
| **Identity** | Foydalanuvchilar, dizayner profillari, OTP, JWT, refresh tokenlar | `AuthService`, `OtpService`, `RefreshTokenStore`, `EskizSmsSender` / `SandboxSmsSender` |
| **Portfolio** | Portfolio ishlari, AI teglash jobi, katalog, uslub xulosasi, rasm hashlash | `PortfolioAiTaggingJob`, `DesignerCatalogService`, `ImageHashService`, `AddVerifiedWorkHandler` |
| **Jobs** | Buyurtmalar, arizalar, Top boostlar, AI dizayner moslashtirish | `OrderService`, `ProposalService`, `DesignerMatchScorer`, `DesignerMatchingService` |
| **Contracts** | Escrow hayot sikli, previewlar, nizolar, baholar, originallik | `Contract`, `EscrowStateMachine`, `ContractPreviewJob`, `WatermarkService`, `OriginalityChecker` |
| **Chat** | Xabarlar, Anti-Leak filtrlash, bloklashlar | `AntiLeakFilter`, `ChatService` |
| **Billing** | To'lovlar, jurnal, komissiya, PRO, boostlar, provayder callbacklari | `ICommissionStrategy`, `IPaymentGateway`, `PaymeMerchantService`, `ClickMerchantService` |
| **AiAssistant** | AI adapter, moda lug'ati, zaxira dvigatel | `IAiAssistant`, `ClaudeAiAssistant`, `KeywordAiAssistant`, `FashionVocabulary` |
| **Shared** | Umumiy yadro | `BaseEntity`, `Result<T>` / `Error`, integratsiya hodisalari, `IFileStorage`, `IJobScheduler`, `IRealtimeNotifier`, `Prices` |

### Dizayn patternlari

| Pattern | Qayerda ishlatiladi |
|---|---|
| **Adapter** | `IPaymentGateway` → `PaymeSandboxAdapter`, `ClickSandboxAdapter`, `PaymeCheckoutAdapter`, `ClickCheckoutAdapter` · `ISmsSender` → `SandboxSmsSender`, `EskizSmsSender` · `IAiAssistant` → `ClaudeAiAssistant`, `KeywordAiAssistant`. Haqiqiy kalitlar berilsa, adapterlar ishga tushishda almashadi; boshqa hech narsa o'zgarmaydi. |
| **Strategy** | `ICommissionStrategy` → `StandardCommission` (10%), `ProCommission` (5%); `CommissionCalculator` pul o'tkazilayotgan paytdagi PRO holatiga qarab tanlaydi |
| **State** | `EscrowStateMachine`: aniq o'tishlar jadvali. `Contract.TransitionTo` noto'g'ri o'tishlarni `invalid_state` bilan rad etadi. |
| **Observer** | MediatR bildirishnomalari. `ContractApprovedEvent` → Billing (balans + jurnal), Portfolio (tasdiqlangan ish + ko'nikma bali), Jobs (buyurtma yakunlandi). `PaymentCompletedEvent` → maqsadiga qarab escrowni to'ldirish, Top buyurtma, PRO yoki boost. |
| **Result** | Servislar turli `Error`lar bilan `Result<T>` qaytaradi (biznes xatolari uchun istisnolarsiz). `ResultExtensions` ularni mashina o'qiy oladigan `code`li RFC 7807 `application/problem+json`ga aylantiradi. |

### So'rov hayot sikli: fon ishlari va izchillik

Sekin ishlar hech qachon so'rovni bloklamaydi. Yuklashlar darhol javob qaytaradi (`aiStatus: "Pending"`, `previewStatus: "Processing"`). Keyin PostgreSQL'da saqlanadigan va xatoda avtomatik qayta uriniladigan Hangfire joblari og'ir ishni bajaradi va SignalR hodisasini yuboradi.

```mermaid
sequenceDiagram
    autonumber
    participant D as Dizayner
    participant API as ContractService
    participant S3 as MinIO
    participant HF as ContractPreviewJob (Hangfire)
    participant C as Buyurtmachi
    D->>API: POST /api/contracts/{id}/submit (multipart)
    API->>S3: asl fayl → private-deliverables
    API-->>D: 200 · status Submitted · previewStatus Processing
    API->>HF: enqueue(contractId, originalKey)
    HF->>S3: asl faylni yuklab olish
    HF->>HF: dHash + boshqa dizaynerlar bilan originallik tekshiruvi
    HF->>HF: kichraytirish + suv belgisi
    HF->>S3: preview.jpg → public-previews
    HF->>HF: PreviewReady · AutoReleaseAt = hozir + 5 kun
    HF-->>C: SignalR ContractUpdated (commitdan keyin)
    HF-->>D: SignalR ContractUpdated (commitdan keyin)
```

**Hodisalar faqat commitdan keyin yuboriladi.** `SignalRRealtimeNotifier` `DbContext`da saqlanmagan o'zgarishlar bo'lsa hodisalarni buferda ushlab turadi. `SavedChanges`da ularni yuboradi, `SaveChangesFailed`da esa tashlab yuboradi. Shuning uchun hodisa kelganda ma'lumotni qayta so'ragan klient hech qachon eskirgan holatni o'qimaydi, rollbackda esa hech narsa yuborilmaydi. Preview jobi poygalardan (race) ham himoyalangan: job ishlayotganda dizayner faylni qayta yuklasa, eskirgan job natijasi tashlab yuboriladi (`SetPreviewReady` asl fayl kalitini tekshiradi). `Hangfire:Enabled=false` bo'lsa, `InlineJobScheduler` joblarni jarayon ichida, alohida DI scope'da ishga tushiradi.

### Ma'lumotlar modeli (asosiy entitylar)

```mermaid
erDiagram
    USER ||--o| DESIGNER_PROFILE : "has (designers)"
    USER ||--o{ ORDER : "posts (clients)"
    ORDER ||--o{ PROPOSAL : receives
    PROPOSAL ||--o| CONTRACT : "accepted into"
    CONTRACT ||--o| DISPUTE : "may have"
    CONTRACT ||--o| REVIEW : "rated by client"
    CONTRACT ||--o| PORTFOLIO_ITEM : "becomes verified work"
    DESIGNER_PROFILE ||--o{ PORTFOLIO_ITEM : owns
    USER ||--o{ TRANSACTION : ledger
    ORDER ||--o{ CHAT_MESSAGE : "conversation scope"

    ORDER {
        jsonb StructuredTzJson "tech pack draft"
        jsonb Tags
        bool IsUrgentTop
    }
    PORTFOLIO_ITEM {
        jsonb AiTags
        jsonb StyleProfileJson
        bigint PerceptualHash
        bool IsVerifiedWork
    }
    CONTRACT {
        string Status
        string PreviewStatus
        bigint DeliverableHash
        jsonb OriginalityWarningJson
        datetime AutoReleaseAt
    }
```

AI natijalari `jsonb`da saqlanadi: buyurtmaning tech packi (`StructuredTzJson`), har bir ishning `StyleProfileJson`i va bitimning `OriginalityWarningJson`i. Shu sababli sxema migratsiyasiz rivojlanishi mumkin, biznes qoidalari so'rov qiladigan hamma narsa esa relyatsion ustunlarda. Sxema tarixi: `InitialCreate` → `BackgroundJobsPaymentsReviews` → `HackathonFashionAi`.

---

## AI quyi tizimi

### Loyihalash tamoyillari

1. **AI adapter, hech qachon majburiy bog'liqlik emas.** `IAiAssistant`ning ikki realizatsiyasi bor. `AiAssistantModule` `ClaudeAiAssistant`ni faqat `Ai:AnthropicApiKey` berilganda ro'yxatdan o'tkazadi. `ClaudeAiAssistant`ning o'zi rad etishda (`stop_reason == "refusal"`), timeoutda yoki har qanday API xatosida `KeywordAiAssistant`ga o'tadi. So'rov hech qachon AI sababli muvaffaqiyatsiz tugamaydi.
2. **Faqat structured output.** Har bir Claude chaqiruvi `additionalProperties: false` va ro'yxatlangan qiymatlar bilan `OutputConfig.Format = JsonOutputFormat { Schema = … }` ishlatadi. Javob har doim parse qilinadi, so'ng boshqariladigan lug'atlar (`FashionVocabulary`, `FashionTags`) bo'yicha **tozalanadi**: noma'lum ish turlari olib tashlanadi, murakkablik `Oddiy | O'rta | Murakkab`ga cheklanadi, narxlar tartiblanadi va musbat qilib qoldiriladi.
3. **O'ylab topilgan spetsifikatsiyalar yo'q.** System promptlar modelga matnda yoki rasmda yo'q har qanday narsa uchun `null` qaytarishni va uni `missingInfo`ga yozishni buyuradi. Zaxira rejim ham xuddi shu shartga amal qiladi.
4. **Yagona umumiy domen lug'ati.** `FashionVocabulary` (kiyimlar, maqsadli guruhlar, siluetlar, matolar, konstruktiv detallar, ish turlari, uslub kalit so'zlari, texnikalar, bozordagi taxminiy narxlar) Claude promptlari va sxemalarini, zaxira rejimning aniqlash qoidalarini va moslashtiruvchining kiyim kalitlarini ta'minlaydi. Shuning uchun ikkala rejim bir tilda gapiradi va natijalari o'zaro almashtiriladi.
5. **Xarajatni hisobga olgan standart sozlamalar.** `Ai:Effort` standart bo'yicha `low`, chunki bu ma'lumot ajratib olish va saralash vazifalari.

```mermaid
flowchart TB
    REQ[Servis chaqiruvi] --> CFG{API kalit bormi?}
    CFG -- yo'q --> KW[KeywordAiAssistant<br/>qoidalar + lug'at]
    CFG -- ha --> CL[ClaudeAiAssistant<br/>JSON-sxema structured output]
    CL --> OK{rad etish / xato?}
    OK -- ha --> KW
    OK -- yo'q --> SAN[FashionVocabulary bo'yicha<br/>tozalash]
    SAN --> OUT["Turlangan natija + source<br/>(claude:model yoki keyword-fallback)"]
    KW --> OUT
```

Har bir natijada `source` maydoni bor (`claude:<model>` yoki `keyword-fallback`), shuning uchun klient ham, baholovchi ham natijani qaysi dvigatel bergani doim ko'rinadi.

### 1. Tech pack qoralamasi

`StructuredTz` (sarlavha, xulosa, topshiriladigan natijalar, kerakli fayllar, ko'nikmalar, byudjet, muddat, teglar, ochiq savollar) `TechPackDraft` bilan kengaytirilgan:

| Maydon | Ma'nosi |
|---|---|
| `garmentType`, `targetGroup`, `silhouette` | masalan `ayollar paltosi` · `ayollar` · `oversize` |
| `fabrics[]` | `{ name, composition, purpose }`, bunda purpose: `asosiy mato`, `astar`, `dublerin` yoki `qo'shimcha mato` |
| `sizeRange`, `quantity` | masalan `42–52`, `50` (ko'rsatilmagan bo'lsa `null`) |
| `constructionDetails[]` | yoqa, yeng, cho'ntaklar, zastyojka, tikuv turlari… |
| `requiredWork[]` | quyidagilardan: `eskiz`, `lekala`, `gradatsiya`, `tech-pack`, `3d-model`, `namuna-tikish`, `texnologik-karta` |
| `complexity`, `complexityReason` | `Oddiy` / `O'rta` / `Murakkab` va bir gaplik izoh |
| `estimatedPriceUzsMin/Max`, `priceReasoning` | so'mda bozor taxmini |
| `missingInfo[]` | dizayner hali aniqlashtirishi kerak bo'lgan narsalar |

Ixtiyoriy referens rasm base64 sifatida yuboriladi (`imageBase64`, `imageContentType`: JPEG, PNG, WebP yoki GIF, ≤ 5 MB; `data:` URL prefiksi ham qabul qilinadi). Zaxira rejimdagi narx taxmini: ish turlari bo'yicha taxminiy narxlar yig'indisi × murakkablik koeffitsiyenti (1.0 / 1.4 / 2.0), −20% / +30% oraliq sifatida, 50 000 so'mgacha yaxlitlangan.

### 2. Uslub profili va dizayner uslub xulosasi

Portfolio teglash jobi har bir ish uchun `StyleProfile` saqlaydi: `workType` (`eskiz`, `lekala`, `3d`, `tech-pack` yoki `tayyor-mahsulot`), `garmentType`, `silhouette`, 3–6 ta `styleKeywords` va `techniques`. `DesignerCatalogService.BuildStyleSummary` ularni profildagi `style` blokiga yig'adi: eng ko'p uchraydigan uslub kalit so'zlari, kiyim turlari, texnikalar va ish turlari. **Tasdiqlangan ishlar 2× hisoblanadi**, shuning uchun dizayner escrow orqali haqiqatan topshirgan ishlar shunchaki yuklaganlaridan ustun turadi.

### 3. Dizayner moslashtirish: ikki bosqichli saralash

```mermaid
flowchart LR
    O["Buyurtma<br/>tech pack + teglar"] --> R["MatchRequirement<br/>kerakli ishlar · teglar · kiyim kaliti"]
    DB[("Barcha dizayner profillari<br/>+ portfolio ishlari")] --> P
    R --> P["1-bosqich: DesignerMatchScorer<br/>(deterministik, unit-testlangan)"]
    P -->|top 10| A["2-bosqich: IAiAssistant.RankDesignersAsync<br/>Claude uslub va eng yaxshi ishlar bo'yicha qayta saralaydi"]
    A -->|top 3| OUT["DesignerMatchDto<br/>ball · sabab · mos ko'nikmalar · ≤ 3 ish rasmi"]
```

**1-bosqich (deterministik dastlabki saralash).** `DesignerMatchScorer` dizayner buyurtmadagi ishning qanchasini **haqiqatan bajarganini** o'lchaydi:

| Signal | Ball |
|---|---|
| Portfolio tegi bilan isbotlangan har bir kerakli ish turi (`lekala` ← `#lekala`/`#konstruktor`, …) | **18**, shu ishlardan biri tasdiqlangan bo'lsa +7 |
| Buyurtmaning boshqa har bir tegi (`#ayollar`, `#ustki-kiyim`, …; ko'pi bilan 5 ta) | **5**, tasdiqlangan bo'lsa +3 |
| Xuddi shu kiyim turidagi ishlar (palto ↔ palto) | **12** + har bir ish uchun 2 (ko'pi bilan 4) + har bir tasdiqlangan ish uchun 1 (ko'pi bilan 4) |
| Kiyim faqat mutaxassislikda tilga olingan | 6 |
| Teng holatda ajratuvchilar | tasdiqlangan ishlar ×1.5 (ko'pi bilan 5), 3★ dan yuqori reyting ×2, bajarilgan buyurtmalar ×0.5 (ko'pi bilan 10), PRO +2 |

Hech qanday mos ishi bo'lmagan dizayner 0 ball oladi va chiqarib tashlanadi. `MatchScore` shu buyurtma uchun mumkin bo'lgan maksimal ballning ulushi (0–99). Domen bo'yicha dalil teng holatda ajratuvchilardan bir tartibga ko'p qiymatga ega, shuning uchun **isbotlangan tajriba har doim mashhurlikdan ustun turadi**.

**2-bosqich (AI qayta saralash).** Claude tech packni va 10 nomzodning har biri uchun mos ko'nikmalari, uslub xulosasi, kiyim turlari, texnikalari, tasdiqlangan ishlar soni, reytingi va eng mos 3 ta ishini oladi. U `matchScore` va faqat berilgan faktlarga asoslangan o'zbekcha `reason` bilan top 3 ni qaytaradi. Natijadagi ID'lar nomzodlar to'plami bo'yicha tekshiriladi. Agar model 3 tadan kam to'g'ri ID qaytarsa, bo'shliqni deterministik saralash to'ldiradi. **Zaxira rejim:** 1-bosqich tartibi, xuddi shu faktlardan yasalgan shablon sabab bilan.

Kirish faqat **buyurtma egasi va adminlar** uchun (dizayner `403` oladi).

### 4. Originallik tekshiruvi (perceptual hash)

`ImageHashService` **64-bitli dHash** hisoblaydi. Rasm 9×8 kulrang ko'rinishga kichraytiriladi va har bir bit piksel o'ng qo'shnisidan yorqinroq ekanini bildiradi. O'lchamni o'zgartirish, qayta siqish va yarim shaffof suv belgisi faqat bir nechta bitni o'zgartiradi; boshqa dizayn esa bitlarning qariyb yarmini o'zgartiradi.

- Hashlar **portfolio yuklashlari**, **seed ishlar**, **tasdiqlangan ishlar** va **bitim topshiriqlari** uchun saqlanadi (`bigint` sifatida; ishorasiz bitlar konvertatsiya qilinmaydi, qayta talqin qilinadi).
- Topshirishda `OriginalityChecker` hashni **boshqa dizaynerlarga** tegishli barcha hashlar bilan solishtiradi (portfolio ishlari va boshqa bitimlarning topshiriqlari). **Hamming masofasi ≤ 10** bo'lgan eng yaqin moslik bitimning `originalityWarning`iga aylanadi (o'xshash ish ID'si, turi, sarlavhasi, rasmi, o'xshashlik foizi, masofa, xabar).
- **Tekis rasmlar** (miniatyurada kulrang oraliq < 12, masalan bo'sh sahifalar) hash olmaydi, shuning uchun ular hech qachon bir-biriga "mos" chiqmaydi.
- Tekshiruv **faqat ogohlantiradi**: topshirishni hech qachon bloklamaydi, xatolar esa istisno sifatida otilmaydi, faqat logga yoziladi. Ogohlantirish buyurtmachiga va admin nizo panelida ko'rsatiladi.
- Solishtirish 64-bitli qiymatlar ustida xotirada `popcount(a ^ b)` bilan bajariladi; bu hatto o'n minglab ishlar uchun ham arzon.

---

## Texnologiyalar steki

| Qatlam | Texnologiya | Versiya |
|---|---|---|
| Runtime / API | ASP.NET Core, controllerlar, Swagger (Swashbuckle) | .NET 10 · Swashbuckle 10.3.1 |
| Saqlash | PostgreSQL + EF Core (Npgsql), migratsiyalar, `jsonb` | PostgreSQL 16 · Npgsql EF 10.0.4 |
| Kesh / holat | Redis: OTP kodlar, refresh tokenlar, SignalR backplane, presence | Redis 7 · StackExchange.Redis |
| Obyekt ombori | MinIO (S3 API): ochiq previewlar, yopiq topshiriqlar, presigned URLlar | Minio SDK 7.0.0 |
| Real vaqt | Redis backplane'li SignalR hub `/hubs/chat` | ASP.NET Core 10 |
| Fon joblari | PostgreSQL ombori bilan Hangfire, `/hangfire` dashboard | Hangfire 1.8.25 · Hangfire.PostgreSql 1.21.1 |
| Domen hodisalari | MediatR bildirishnomalari | MediatR 12.5.0 |
| Tasvirlar | Suv belgilari, miniatyuralar, perceptual hash, placeholder yaratish | SixLabors.ImageSharp 3.1.12 · Drawing 2.1.7 |
| AI | Rasmiy Anthropic C# SDK orqali Claude (structured outputs + vision) | Anthropic 13.20.0 |
| To'lovlar | Payme Merchant API (JSON-RPC 2.0), Click SHOP-API, sandbox adapterlar | — |
| SMS | Eskiz.uz adapteri, sandbox adapter | — |
| Veb | Next.js App Router, React, TypeScript, Tailwind CSS, SignalR klient | Next 15.5 · React 19.1 · Tailwind 4 |
| Testlar | xUnit (unit), haqiqiy SignalR klientli Node E2E | xUnit 2.9.3 · Node 18+ |
| Infratuzilma | Docker Compose (PostgreSQL, Redis, MinIO, ixtiyoriy API konteyneri) | — |
| Mobil *(rejada)* | Flutter 3, Riverpod/BLoC, Dio, SignalR klient | — |

---

## Ishga tushirish

### Talablar

| Vosita | Nima uchun kerak |
|---|---|
| Docker (Desktop yoki Engine) va Compose v2 | PostgreSQL, Redis, MinIO |
| [.NET 10 SDK](https://dotnet.microsoft.com/download) | Backend (`api` compose profilidan foydalansangiz shart emas) |
| Node.js 18+ | Veb ilova va E2E skriptlar |

### 1. Infratuzilma

```bash
git clone https://github.com/Dilnoza21/fashire.git
cd fashire
cp .env.example .env          # ixtiyoriy: portlar, login-parollar, MinIO image
docker compose up -d          # PostgreSQL 16, Redis 7, MinIO
```

### 2. Backend API

```bash
cd backend
dotnet run --project src/Host.Api      # Development profili → http://localhost:5000
```

Ishga tushganda API **EF Core migratsiyalarini qo'llaydi** (PostgreSQL ishga tushguncha qayta urinadi), **MinIO bucketlarini yaratadi** va **demo ma'lumotlarni** qayta takrorlanmaydigan tarzda (idempotent) qo'shadi. U sandbox rejimida ishga tushadi (OTP `12345`, bir klikli to'lovlar, kalit so'zli AI), shuning uchun tashqi akkauntlar kerak emas.

| URL | Vazifasi |
|---|---|
| http://localhost:5000/swagger | Swagger UI (**Authorize** ni bosing va JWT kiriting) |
| http://localhost:5000/health | Holat tekshiruvi (bazaga ulanishni tekshiradi) |
| http://localhost:5000/hangfire | Hangfire dashboard (faqat lokal so'rovlar) |
| http://localhost:9001 | MinIO konsoli (`minioadmin` / `minioadmin123`) |
| `ws://localhost:5000/hubs/chat` | SignalR hub |

**Faqat konteynerlar bilanmi?** `docker compose --profile api up -d --build` `backend/Dockerfile`ni yig'adi (ko'p bosqichli SDK → ASP.NET runtime, root bo'lmagan foydalanuvchi, suv belgisi matni uchun DejaVu shriftlari) va API'ni infratuzilma yonida 5000-portda ishga tushiradi.

**Telefonlar va emulyatorlar.** Launch profil faqat `localhost`ga bog'lanadi. API'ga lokal tarmoqdan kirish uchun `--no-launch-profile` bilan ishga tushiring (bu `appsettings.json`dagi `http://*:5000`ni ishlatadi; `ASPNETCORE_ENVIRONMENT=Development`ni o'zingiz o'rnating). Android emulyatorlar hostga `http://10.0.2.2:5000` orqali kiradi; preview URLlari ham ochilishi uchun `Minio__PublicBaseUrl=http://10.0.2.2:9000` ni o'rnating.

### 3. Veb ilova

```bash
cd web
npm install
npm run dev                   # http://localhost:3000
```

Ilova standart bo'yicha `http://localhost:5000`ga murojaat qiladi. Boshqa manzil uchun `web/.env.local` faylini yarating va unga `NEXT_PUBLIC_API_URL=http://<host>:5000` yozing. Production build: `npm run build && npm start`. API'ning CORS siyosati `localhost:3000`, loopback, lokal tarmoq (`192.168.*`, `10.*`) va Android emulyatorga SignalR uchun credentials bilan ruxsat beradi.

| Sahifa | Nimani ko'rsatadi |
|---|---|
| `/login` | Telefon + OTP, hamda bir klikli **demo buyurtmachi** va **demo dizayner** (Nodira Yusupova) |
| `/client/new` | Buyurtma matni + ixtiyoriy eskiz → AI tech pack → joylash (ixtiyoriy Top bilan) |
| `/orders/[id]` | AI tanlagan top 3 dizayner, arizalar, tech pack; dizaynerlar ariza yubora oladi |
| `/designers/[id]` | Portfolio, AI teglar, uslub xulosasi, tasdiqlangan ishlar |
| `/contracts/[id]` | Escrow to'lov oynasi (Payme/Click sandbox), suv belgili preview, originallik ogohlantirishi, komissiya, tasdiqlash / nizo |
| `/chat/[orderId]` | Anti-Leak ogohlantirishlari bilan real vaqt SignalR chat |
| `/client` | Kabinet: bitimlar, buyurtmalar, arizalar / buyurtmalar lentasi |

---

## Demo akkauntlar

Birinchi ishga tushishda yaratiladi. Sandbox rejimida **istalgan** raqam uchun OTP `12345`.

| Rol | Telefon | Profil |
|---|---|---|
| Admin | `+998900000001` | Nizolar, moliya statistikasi, Anti-Leak jurnali |
| Dizayner (PRO) | `+998900000002` | Madina Karimova: PRO (5% komissiya), reklamada |
| Dizayner | `+998900000003` | Jasur Rahimov: bepul tarif (10%, oyiga 5 ta ariza) |
| Buyurtmachi | `+998900000004` | "Ipak Yo'li" tikuv fabrikasi: seed buyurtmalar, jumladan demo palto buyurtmasi |
| Buyurtmachi | `+998900000005` | Nafis Brend do'koni |

**Hakaton showcase dizaynerlari** (`+998900000011` … `+998900000016`), har birida AI teglar, uslub profillari va perceptual hashlarga ega 3–4 ta portfolio ishi bor (ba'zilari tasdiqlangan):

| Telefon | Dizayner | Yo'nalish |
|---|---|---|
| `…011` | Nodira Yusupova | Ustki kiyim konstruktori (palto, kurtka, trench): lekala, gradatsiya, texnologik kartalar |
| `…012` | Gulnora Saidova (PRO) | Kelinlik va kechki ko'ylaklar |
| `…013` | Shahlo Ergasheva | Bolalar kiyimi va maktab formasi |
| `…014` | Timur Abdullayev (PRO) | 3D modeler (CLO3D, Marvelous Designer) |
| `…015` | Dilfuza Karimova | Milliy uslub: atlas, adras, zardo'zi |
| `…016` | Bekzod Nazarov | Sport kiyim va trikotaj |

Bir klikli kirish (faqat Development, `Auth:EnableDemoLogin=true`):

```bash
curl -X POST localhost:5000/api/auth/demo-login -H "Content-Type: application/json" -d '{"role":"Client"}'
# role: Client | Designer | Admin   (ixtiyoriy "phone" ma'lum seed foydalanuvchini tanlaydi)
```

Oddiy oqim: `POST /api/auth/send-otp {"phone":"+998901234567"}` → `POST /api/auth/verify-otp {"phone":"…","code":"12345","role":"Designer","fullName":"…"}`. Har bir kirish `accessToken` (60 daqiqa) va `refreshToken` (30 kun) qaytaradi. `POST /api/auth/refresh` juftlikni almashtiradi va eski tokenni bekor qiladi; `POST /api/auth/logout` uni o'chiradi.

---

## Konfiguratsiya

Sozlamalar `backend/src/Host.Api/appsettings.json`da. Istalganini `Section__Key` ko'rinishidagi muhit o'zgaruvchilari bilan qayta belgilash mumkin. **Har bir tashqi integratsiya ixtiyoriy**: bo'sh kalit sandbox adapterni tanlaydi.

| Kalit | Standart | Vazifasi |
|---|---|---|
| `ConnectionStrings__Postgres` | `Host=localhost;Port=5432;…` | PostgreSQL |
| `ConnectionStrings__Redis` | `localhost:6379` | Redis |
| `Jwt__Secret` | dev qiymat | **Productionda almashtiring** (32 belgidan qisqa bo'lsa, ishga tushish to'xtaydi) |
| `Jwt__AccessTokenMinutes` / `Jwt__RefreshTokenDays` | `60` / `30` | Tokenlar muddati |
| `Auth__EnableDemoLogin` | faqat Development'da `true` | Bir klikli demo kirish |
| `Sms__EskizEmail`, `Sms__EskizPassword` | bo'sh → sandbox | Eskiz.uz; berilsa, haqiqiy tasodifiy OTP yuboriladi |
| `Payments__Payme__MerchantId`, `…__SecretKey` | bo'sh → sandbox | Haqiqiy Payme checkout + Merchant API kaliti |
| `Payments__Click__ServiceId`, `…__MerchantId`, `…__SecretKey` | bo'sh → sandbox | Haqiqiy Click checkout + SHOP-API imzo kaliti |
| `Payments__Payme__AllowedIps__0…`, `Payments__Click__AllowedIps__0…` | bo'sh → istalgan IP | Provayder callback IP/CIDR'lari. **Productionda o'rnating** (aks holda ishga tushishda ogohlantirish chiqadi). |
| `Ai__AnthropicApiKey` | bo'sh → kalit so'zli zaxira | Tech pack, uslub profillari va moslashtirish uchun Claude'ni yoqadi |
| `Ai__Model` / `Ai__Effort` | `claude-opus-5-5` / `low` | Model va effort (`low`, `medium`, `high`) |
| `Minio__Endpoint`, `Minio__PublicBaseUrl` | `localhost:9000` | Ombor manzili; `PublicBaseUrl` — brauzer va telefonlar ko'radigan manzil, presigned havolalar aynan unga imzolanadi |
| `Hangfire__Enabled` | `true` | `false` bo'lsa, joblar jarayon ichida darhol bajariladi |
| `Cors__Origins` | `localhost:3000`, `127.0.0.1:3000` | Qo'shimcha ruxsat etilgan originlar |

Docker Compose uchun infratuzilma o'zgaruvchilari (portlar, login-parollar, `MINIO_IMAGE`, `API_PORT`, `MINIO_PUBLIC_URL`, `ANTHROPIC_API_KEY`) [`.env.example`](.env.example)da yozilgan.

---

## API tavsifi

Barcha endpointlar Swagger'da interaktiv hujjatlangan. Xatolar RFC 7807 (`application/problem+json`) formatida va mashina o'qiy oladigan `code` bilan qaytadi:

```json
{ "type": "text_too_short", "title": "Vazifani kamida 10 ta belgida yozing", "status": 400, "code": "text_too_short" }
```

Biznes xatolari status kodlariga shunday mos keladi: validatsiya → 400, `forbidden` → 403, `not_found` → 404, `invalid_state` yoki `already_applied` kabi ziddiyatlar → 409, `proposal_limit` → 429, to'lov xatosi → 402.

| Bo'lim | Endpointlar | Kirish |
|---|---|---|
| **Auth** | `POST /api/auth/send-otp` · `verify-otp` · `demo-login` · `refresh` · `logout` · `GET /api/auth/me` | ochiq / autentifikatsiyalangan |
| **Dizaynerlar** | `GET /api/designers` (reklamadagi → PRO → ko'nikma → reyting) · `GET /api/designers/{id}` (uslub xulosasi bilan) · `GET /api/designers/{id}/reviews` · `PUT /api/designers/me` | ochiq / Designer |
| **Portfolio** | `POST /api/portfolio` (multipart; AI teglar fonda) · `GET /api/portfolio/designer/{id}` · `GET /api/portfolio/my` · `DELETE /api/portfolio/{id}` | Designer / ochiq |
| **Buyurtmalar** | `POST /api/orders/generate-tz` · `POST /api/orders` (`makeUrgentTop`, `topDurationDays` 7/14) · `GET /api/orders` (lenta, shoshilinchlar birinchi) · `GET /api/orders/my` · `GET /api/orders/{id}` · `POST /api/orders/{id}/boost-top` · `POST /api/orders/{id}/cancel` | Client / ochiq |
| **AI moslashtirish** | `GET /api/orders/{id}/matches` | buyurtma egasi, Admin |
| **Arizalar** | `POST /api/orders/{id}/proposals` · `GET /api/orders/{id}/proposals` (PRO birinchi) · `GET /api/proposals/my` · `POST /api/proposals/{id}/accept` → bitim · `POST /api/proposals/{id}/reject` | Designer / Client |
| **Bitimlar** | `GET /api/contracts/my` · `GET /api/contracts/{id}` (`originalityWarning` bilan) · `POST …/fund` · `POST …/submit` (multipart) · `POST …/approve` · `POST …/review` · `POST …/dispute` · `GET …/deliverable` (presigned URL) | ishtirokchilar |
| **Chat** | `GET /api/chat/conversations` · `GET /api/chat/presence?userIds=` · `GET /api/chat/{orderId}/messages?peerId=` · `POST /api/chat/messages` (REST zaxira) | Client, Designer |
| **Billing** | `GET /api/billing/pricing` · `POST /api/billing/pro` · `POST /api/billing/designer-boost` · `POST /api/billing/withdraw` · `GET /api/billing/transactions` | Designer / autentifikatsiyalangan |
| **Provayder callbacklari** | `POST /api/billing/payme` · `POST /api/billing/click/prepare` · `POST /api/billing/click/complete` | Payme / Click (IP allow-list) |
| **Admin** | `GET /api/admin/stats` · `GET /api/admin/disputes` · `GET /api/admin/disputes/{id}` · `POST /api/admin/disputes/{id}/resolve` · `GET /api/admin/blocked-messages` · `GET /api/admin/users` · `POST /api/admin/users/{id}/unmute` | Admin |

<details>
<summary><b>Misol:</b> tech pack yaratish va mos dizaynerlarni olish</summary>

```bash
TOKEN=$(curl -s -X POST localhost:5000/api/auth/demo-login -H 'Content-Type: application/json' \
  -d '{"role":"Client"}' | jq -r .accessToken)

curl -s -X POST localhost:5000/api/orders/generate-tz \
  -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' \
  -d '{"text":"Ayollar uchun kuzgi palto, oversize siluet, 42–52 o'"'"'lchamlar, 50 dona partiya. Lekala va gradatsiya kerak, texnologik karta bilan."}'
```

Javob (qisqartirilgan, zaxira rejim):

```json
{
  "category": "lekala",
  "tags": ["#lekala", "#konstruktor", "#ayollar", "#ustki-kiyim"],
  "source": "keyword-fallback",
  "techPack": {
    "garmentType": "ayollar paltosi",
    "targetGroup": "ayollar",
    "silhouette": "oversize",
    "fabrics": [],
    "sizeRange": "42–52",
    "quantity": 50,
    "requiredWork": ["lekala", "gradatsiya", "texnologik-karta"],
    "complexity": "Murakkab",
    "estimatedPriceUzsMin": 2550000,
    "estimatedPriceUzsMax": 4150000,
    "missingInfo": [
      "Mato tanlanmagan",
      "O'lchamlar jadvali (tabel mer) berilmagan",
      "Konstruktiv detallar (yoqa, yeng, cho'ntak, zastyojka) ko'rsatilmagan"
    ]
  }
}
```

Qaytgan obyektni `POST /api/orders`ga `structuredTz` sifatida yuboring, so'ng `GET /api/orders/{id}/matches`ni chaqiring. Har bir moslik shunday ko'rinishda: `{ designerId, fullName, isPro, matchScore, reason, matchedSkills, topWorkImageUrls, source }`.

</details>

### To'lov provayderlari bilan integratsiya

To'lov endpointlari `{"provider": "payme" | "click"}` qabul qiladi. Sandbox rejimida javob darhol `Completed`. Haqiqiy kalitlar bilan javob `checkoutUrl` bilan `Pending` bo'ladi, provayder esa to'lovni serverdan serverga tasdiqlaydi:

- **Payme Merchant API** (`/api/billing/payme`, JSON-RPC 2.0): `CheckPerformTransaction`, `CreateTransaction`, `PerformTransaction`, `CancelTransaction`, `CheckTransaction`, `GetStatement`. Basic auth `Paycom:{key}`, summalar tiyinda, Payme xato kodlari (`-31001`, `-31003`, `-31007`, `-31008`, `-31050`, `-31051`, `-32504`…) va 12 soatlik yaratish timeouti. Bajarilgan to'lovni Payme orqali bekor qilib bo'lmaydi; qaytarish nizo oqimi orqali bo'ladi.
- **Click SHOP-API** (`/api/billing/click/prepare` va `/complete`, form-encoded): MD5 `sign_string` tekshiruvi, `merchant_prepare_id` aylanmasi, Click xato kodlari (`-1`, `-2`, `-4`, `-5`, `-6`, `-9`).
- Ikkalasi ham **idempotent** (takroriy callback xaridni ikki marta qo'llamaydi) va chaqiruvchining IP manzilini `AllowedIps` bo'yicha tekshiradi. Reverse proxy ortida `X-Forwarded-For` hisobga olinadi.

---

## Real vaqt hodisalari (SignalR)

`/hubs/chat?access_token=<JWT>` ga ulaning. Presence hisoblagichlari Redis'da, backplane ham Redis, shuning uchun ikkalasi bir nechta API nusxasida ishlaydi.

| Yo'nalish | Nomi | Ma'lumot |
|---|---|---|
| klient → server | `SendMessage` | `{ orderId, receiverId?, content }` |
| klient → server | `Typing` | `(orderId, receiverId)` |
| server → qabul qiluvchi | `ReceiveMessage` | xabar |
| server → yuboruvchi | `MessageSent` | `{ message, delivered: true }` |
| server → yuboruvchi | `MessageBlocked` | `{ message, delivered: false, warning, violationCount, mutedUntil }` |
| server → ikkala tomon | `ContractUpdated` | `{ contractId, orderId, status, previewStatus }` (`GET /api/contracts/{id}`ni qayta so'rang) |
| server → dizayner | `PortfolioItemUpdated` | portfolio ishi (AI teglar va uslub tayyor) |
| server → to'lovchi | `PaymentCompleted` | `{ transactionId, purpose, amount, provider, referenceId }` |

Chat buyurtmaning egasi bilan unga ariza yuborgan har qanday dizayner o'rtasida ochiladi. Anti-Leak ikki tomon o'rtasidagi bitim **Approved** bo'lguncha faol. Bloklangan xabarlar admin jurnali uchun `IsBlocked = true` bilan saqlanadi va hech qachon yetkazilmaydi.

---

## Biznes qoidalari

### Monetizatsiya

Narxlar bitta joyda (`Shared/Payments/Money.cs`) belgilangan va `GET /api/billing/pricing` orqali beriladi.

| Daromad | To'lovchi | Narx | Qoida |
|---|---|---|---|
| Bitim komissiyasi | Dizayner | **10%** (bepul) · **5%** (PRO) | Pul o'tkazilganda: `Commission = Total × Rate`, `DesignerNet = Total − Commission`; foiz **o'tkazish paytidagi** PRO holatidan olinadi |
| PRO akkaunt | Dizayner | **49 000 so'm / 30 kun** | 5% komissiya, cheksiz arizalar (bepul: oyiga 5 ta), arizalar birinchi ko'rsatiladi |
| Top buyurtma | Buyurtmachi | **29 000 so'm / 7 kun** · 58 000 / 14 kun | `SHOSHILINCH` nishoni, buyurtmalar lentasining tepasi |
| Dizayner boost | Dizayner | **25 000 so'm / 7 kun** · 50 000 / 14 kun | Dizaynerlar katalogining tepasi |

Spetsifikatsiya faqat 7 kunlik reklama narxini belgilaydi; 14 kunlik narx aynan 2× qilib belgilangan. PRO yoki boostni muddatidan oldin yangilash joriy davrni **uzaytiradi**, har soatlik Hangfire jobi esa muddati o'tgan belgilarni o'chiradi.

### Escrow hayot sikli

```mermaid
stateDiagram-v2
    [*] --> AwaitingFunding: buyurtmachi arizani qabul qiladi
    AwaitingFunding --> Funded: Payme / Click to'lovi tasdiqlandi
    Funded --> Submitted: dizayner ishni yuklaydi (preview job)
    Submitted --> Submitted: qayta yuklash
    Submitted --> Approved: buyurtmachi tasdiqlaydi / 5 kundan keyin avtomatik
    Funded --> Disputed
    Submitted --> Disputed
    Disputed --> Approved: admin → dizaynerga
    Disputed --> Refunded: admin → mijozga
    Approved --> [*]
    Refunded --> [*]
```

- **Topshirish.** Asl fayl yopiq bucketga tushadi; job tugaguncha `previewStatus` `Processing` bo'ladi. Rasm bo'lmagan fayllar (PDF, DXF lekalalar…) xuddi shu suv belgili avtomatik yaratilgan placeholder kartochka oladi. Buyurtmachi faqat preview `Ready` bo'lgandan keyin tasdiqlay oladi.
- **Tasdiqlash.** Komissiya qo'llanadi, sof summa `AvailableBalance`ga qo'shiladi va jurnal yozuvlari yaratiladi. Toza 800 px miniatyura **tasdiqlangan ish**ga aylanadi (topshiriqning perceptual hashi bilan), `CompletedOrdersCount` va `SkillScore` oshadi, buyurtma `Completed` bo'ladi.
- **Asl fayl.** Buyurtmachiga faqat tasdiqlangandan keyin, **15 daqiqalik presigned URL** sifatida ochiladi. Dizayner va adminlar (nizolar uchun) unga doim kira oladi.
- **Avtomatik o'tkazish.** Har soatlik Hangfire jobi `AutoReleaseAt` muddati (preview tayyor + 5 kun) o'tgan `Submitted` bitimlarni tasdiqlaydi. Nizo ochilsa, soat to'xtaydi.
- **Baho.** Tasdiqlangandan keyin buyurtmachi dizaynerni bir marta baholay oladi (1–5 yulduz + izoh).

### Anti-Leak filtri

`AntiLeakFilter` NFKC normallashtirilgan matn ustida source-generated, kompilyatsiya qilingan regexlardan foydalanadigan sof funksiya; 50 ms chegarasidan ancha tez ishlaydi.

| Qoida | Bloklanadigan misollar |
|---|---|
| `phone` | `+998 90 123 45 67`, `901234567`, `(90) 123-45-67` |
| `card` | 13–19 xonali raqamlar, `8600…`, `9860…`, `5614…` |
| `username` | `@madina_design`, `@ user` |
| `link` | `http(s)://`, `www.`, `t.me`, `instagram.com`, `site.uz` |
| `email` | `name@gmail.com` |
| `messenger` | `telegramga yozing`, `WhatsApp`, `инстаграм` |
| `spelled_phone` | `to'qson bir bir ikki uch to'rt…`, `девять ноль один…` |

Narxlarga ruxsat beriladi: `1 500 000 so'm`, `2.000.000`, `1500000 сум`. Har uchinchi qoidabuzarlik yuboruvchini 24 soatga bloklaydi; admin bloklashni olib tashlab, hisoblagichni nolga tushira oladi.

---

## Testlash va tekshiruv

```bash
# Unit testlar (99 ta)
cd backend && dotnet test

# Development rejimidagi ishlayotgan API'ga qarshi end-to-end (53 ta tekshiruv; qayta ishga tushirish xavfsiz)
cd scripts && npm install
node e2e-smoke.mjs                      # yoki: node e2e-smoke.mjs http://localhost:5000
node e2e-smoke.mjs --demo               # faqat hakaton demo (tech pack → buyurtma → moslik → uslub)

# Test merchant kalitlari bilan ishlaydigan ikkinchi API nusxasiga qarshi Payme / Click callbacklari (27 ta tekshiruv)
# Uni shunday ishga tushiring:
#   Urls=http://localhost:5001 Payments__Payme__MerchantId=test-merchant Payments__Payme__SecretKey=payme-test-key \
#   Payments__Click__ServiceId=777 Payments__Click__MerchantId=888 Payments__Click__SecretKey=click-test-key
node payment-callbacks.mjs http://localhost:5001
```

**Unit testlar qamrovi** (`backend/tests/Fashire.UnitTests`, xUnit):

| Test klassi | Nimani kafolatlaydi |
|---|---|
| `AntiLeakFilterTests` | Har bir leak qoidasi, bloklanmasligi kerak bo'lgan oddiy xabarlar va narxlar, 50 ms chegarasi |
| `BusinessRulesTests` | Komissiya strategiyalari (muddati o'tgan PRO bilan), escrow o'tishlar jadvali, ariza limitlari, PRO yangilash, 24 soatlik bloklash, kalit so'zli AI zaxira |
| `PaymentsAndRatingTests` | Click imzolari, Payme autentifikatsiyasi va JSON-RPC xatolari, IP allow-list (CIDR bilan), o'rtacha reyting, 7/14 kunlik reklama narxlari va boost uzaytirish |
| `WatermarkServiceTests` | 1200 px gacha kichraytirish (hech qachon kattalashtirmaslik), suv belgisi qo'llanishi, rasm bo'lmagan fayllar, TIFF va buzilgan fayllar uchun placeholder kartochkalar |
| `TechPackTests` | Demo buyurtma tech packka aylanadi; noaniq so'rovlarda hech narsa o'ylab topilmaydi; kiyim/guruhni aniqlash; mato vazifasi va tarkibi; so'z boshidan kalit so'z moslash; narxning masshtablanishi |
| `StyleProfileTests` | Uslub xulosasida tasdiqlangan ishlarning 2× og'irligi, kalit so'zdan uslub chiqarish, uslub profili bilan zaxira rasm teglash |
| `DesignerMatchingTests` | Palto uchun ustki kiyim konstruktori ko'ylak eskizchisidan yutadi; tasdiqlangan > o'zi yuklagan; faqat mashhurlik hech qachon yutmaydi; bonuslar faqat teng holatni ajratadi; mutaxassislik bo'yicha zaxira; zaxira saralash sabablari |
| `ImageHashTests` | Bir xil → masofa 0; o'lchami o'zgartirilgan → ≤ 4; suv belgili preview → ≤ 10; boshqa dizaynlar → > 20; tekis rasmlar va rasm bo'lmagan fayllar hash olmaydi; `bigint`da saqlash to'g'ri qaytadi |

**E2E to'plam** (`scripts/e2e-smoke.mjs`) haqiqiy API'ni REST va haqiqiy SignalR klient orqali boshqaradi. U hakaton demoni ishga tushiradi, so'ng OTP orqali ro'yxatdan o'tish, refresh tokenni almashtirish va chiqish, SignalR presence, AI TZ, 14 kunlik Top boostli buyurtma, arizalar (PRO birinchi), REST va hub orqali bloklangan telefon, Telegram va karta xabarlari, real vaqtda yetkazish kechikishi, fonda teglanadigan portfolio yuklash, escrowni to'ldirish, Hangfire yasagan preview bilan topshirish, 5% komissiya bilan tasdiqlash, dizayner balansi, tasdiqlangan ish, asl faylning presigned havolasi va baholashni tekshiradi. Keyin dizayner **boshqa dizaynerning ishini nusxalab** topshiradigan nizo o'tkaziladi: originallik ogohlantirishi buyurtmachiga ham, adminga ham yetib boradi va admin pulni qaytaradi. Oxirida 14 kunlik dizayner boost, admin moliya statistikasi va REST kechikishi tekshiriladi.

**Ushbu README uchun tekshiruv.** `hackathon-ai` branchida: `dotnet build` (0 xato), `dotnet test` (**99/99 o'tdi**), `node e2e-smoke.mjs` (**53/53 tekshiruv**, ketma-ket ikki marta), `node e2e-smoke.mjs --demo` (6/6), `web/` ichida `npm run build` va `npm run lint` (toza). Shu ishga tushirishda hub orqali xabar yetkazish **5 ms** (maqsad < 1 s), REST o'rtacha **3.9 ms**, **p95 8.0 ms** (90 ta so'rov; maqsad < 300 ms) bo'ldi. Bu lokal stekdagi bir foydalanuvchili smoke o'lchovlar, yuklama testi emas.

---

## Xavfsizlik va maxfiylik

| Masala | Choralar |
|---|---|
| Autentifikatsiya | Qisqa muddatli JWT access tokenlar (60 daqiqa). Shaffof bo'lmagan refresh tokenlar bir martalik va har bir yangilashda almashadi; **faqat SHA-256 hashi saqlanadi** (Redis). |
| OTP suiiste'moli | 5 daqiqalik TTL, qayta yuborishdan oldin 30 soniya kutish, ko'pi bilan 5 ta tekshirish urinishi |
| Avtorizatsiya | Har bir controllerda rolga asoslangan (`Client`, `Designer`, `Admin`) va servislarda resursga egalikni tekshirish (masalan, mosliklarni faqat buyurtma egasi ko'radi; bitimni faqat ishtirokchilar ko'radi) |
| Fayllar maxfiyligi | Asl fayllar yopiq bucketda qoladi va faqat tasdiqlangandan keyin 15 daqiqalik presigned URL sifatida beriladi. Buyurtmachilar suv belgili, past sifatli previewlarni ko'radi. |
| Ishonchsiz rasmlar | Barcha yuklashlar uchun bitta himoyalangan dekoder: faqat JPEG/PNG/WebP/GIF/BMP, faqat birinchi kadr, **metama'lumotlar o'tkazib yuboriladi** (ICC parse qilinmaydi; EXIF/GPS ham olib tashlanadi). Bu qaysi ImageSharp zaifliklaridan himoya qilishi [Uchinchi tomon litsenziyalari](#uchinchi-tomon-litsenziyalari) bo'limida. |
| Yuklash limitlari | Portfolio rasmlari ≤ 10 MB, topshiriqlar ≤ 50 MB, referens rasmlar ≤ 5 MB, so'rov tanasi ≤ 60 MB |
| To'lov callbacklari | Imzo / Basic-auth tekshiruvi, idempotentlik, IP/CIDR allow-list, `X-Forwarded-For` qo'llab-quvvatlash |
| Konfiguratsiya | `Jwt:Secret` 32 belgidan qisqa bo'lsa, ishga tushish to'xtaydi. Demo kirish faqat Development'da yoqilgan. |
| Ma'lumotlar joylashuvi | Barcha shaxsiy ma'lumotlar deploymentning o'z PostgreSQL va MinIO'sida qoladi. Productionda ularni *Shaxsga doir ma'lumotlar to'g'risida*gi qonun talabiga ko'ra O'zbekistonda joylashtiring (`docs/`dagi spetsifikatsiyaga qarang). |

---

## Repozitoriy tuzilishi

```text
fashire/
├── docker-compose.yml              # PostgreSQL 16, Redis 7, MinIO (+ ixtiyoriy "api" profili)
├── .env.example                    # infratuzilma va backend sozlamalari namunasi
├── CLAUDE.md                       # asl texnik topshiriq (o'zbek tilida)
├── docs/                           # spetsifikatsiya (TZ) PDF ko'rinishida
├── scripts/
│   ├── e2e-smoke.mjs               # E2E: REST + haqiqiy SignalR klient + kechikish; pitch uchun --demo
│   └── payment-callbacks.mjs       # Payme / Click merchant callback testlari
├── web/                            # Next.js 15 ilova (App Router, TypeScript, Tailwind 4)
│   └── src/
│       ├── app/                    # login, client, orders/[id], designers/[id], contracts/[id], chat/[orderId]
│       ├── components/             # moslik kartochkasi, tech pack varag'i, to'lov oynasi, ball halqasi…
│       └── lib/                    # API klient (tokenni jimgina yangilash), sessiya ombori, turlar
└── backend/
    ├── Dockerfile                  # ko'p bosqichli, root bo'lmagan runtime
    ├── Directory.Build.props       # umumiy build sozlamalari, hujjatlangan NuGet audit istisnolari
    ├── Fashire.slnx
    ├── src/
    │   ├── Host.Api/               # Program.cs, controllerlar, ChatHub, presence, Hangfire, seederlar, migratsiyalar
    │   ├── Shared/                 # BaseEntity, Result<T>, integratsiya hodisalari, ombor/job/realtime abstraksiyalari, narxlar
    │   └── Modules/
    │       ├── Identity/           # foydalanuvchilar, dizayner profillari, OTP (Eskiz adapteri), JWT, refresh tokenlar
    │       ├── Portfolio/          # yuklashlar, AI teglash jobi, katalog + uslub xulosasi, tasdiqlangan ish, rasm hashlash
    │       ├── Jobs/               # buyurtmalar, tech pack TZ, Top boost, arizalar, Matching/ (scorer + servis)
    │       ├── Contracts/          # escrow holat mashinasi, preview job, suv belgisi, originallik, nizolar, baholar
    │       ├── Chat/               # AntiLeakFilter + ChatService
    │       ├── Billing/            # shlyuzlar, Payme/Click merchant servislari, komissiya strategiyalari, jurnal
    │       └── AiAssistant/        # IAiAssistant, Claude adapteri, kalit so'zli zaxira, FashionVocabulary
    └── tests/Fashire.UnitTests/    # xUnit (99 ta test)
```

---

## Muammolarni hal qilish

| Belgi | Yechim |
|---|---|
| `password authentication failed for user "postgres"` | 5432-portni lokal PostgreSQL band qilgan. `.env`da `POSTGRES_PORT=5433` qo'ying, `docker compose up -d`ni ishga tushiring va API'ni `ConnectionStrings__Postgres=Host=localhost;Port=5433;Database=fashion_mvp_db;Username=postgres;Password=postgres123` bilan ishga tushiring. |
| `pull access denied for minio/minio` | MinIO endi Docker Hub'da community imagelarni chiqarmaydi. Compose fayli standart bo'yicha `cgr.dev/chainguard/minio:latest`ni ishlatadi; bu registry ochilmasa, `.env`dagi `MINIO_IMAGE=` bilan almashtiring. |
| Previewlarda matn o'rniga chiziqlar | Hostda shriftlar yo'q (yengil Linux imagelar). `fonts-dejavu-core` kabi shrift paketini o'rnating; API Dockerfile buni allaqachon qiladi. |
| API konteyneridan kelgan preview havolalari ochilmaydi | `Minio__PublicBaseUrl` brauzer yoki telefondan ochiladigan bo'lishi kerak (standart `http://localhost:9000`; `.env`da `MINIO_PUBLIC_URL`ni o'rnating). |
| Node yoki brauzerdan `localhost:5000` rad etiladi | 5000-portni boshqa dastur ishlatmayotganini tekshiring. `--no-launch-profile` bilan API `http://*:5000`da tinglaydi (IPv4 va IPv6). |
| Veb ilova "Server bilan aloqa yo'q" deydi | API ishlamayapti yoki `web/.env.local`dagi `NEXT_PUBLIC_API_URL` noto'g'ri hostni ko'rsatmoqda. |
| `source` doim `keyword-fallback` | `Ai__AnthropicApiKey` o'rnatilmagan yoki API chaqiruvi muvaffaqiyatsiz tugagan (loglarda `Claude … failed, using …`ni qidiring). |

---

## Rivojlanish rejasi va cheklovlar

**Bajarildi**

- [x] Infratuzilma (Docker Compose), to'lovlar, SMS va AI uchun sandbox adapterlar
- [x] Backend: refresh tokenni almashtiradigan auth, portfolio + AI teglar, buyurtmalar + AI TZ, arizalar, Anti-Leak chat, escrow + suv belgisi, komissiya, PRO va boostlar (7/14 kun), nizolar, baholar, Hangfire joblari, seed ma'lumotlar
- [x] Payme Merchant API va Click SHOP-API callbacklari, Redis SignalR backplane va presence, API Dockerfile
- [x] Moda AI: tech pack qoralamalari (matn + referens rasm), Vision uslub profillari, ikki bosqichli dizayner moslashtirish, perceptual hash bilan originallik tekshiruvi
- [x] Veb (Next.js 15): demo kirish, Top opsiyali AI tech pack buyurtma formasi, AI moslashtirish, arizalar, uslub xulosali dizayner portfoliosi, escrow bitim (to'lov oynasi, suv belgili preview, originallik, komissiya, tasdiqlash/nizo), real vaqt Anti-Leak chat, kabinet, admin panel (moliya kartochkalari, nizolarni hal qilish, Anti-Leak jurnali, blokdan chiqarish), UZ/RU/EN interfeys, rolga qarab navigatsiya
- [x] Unit testlar (99), E2E smoke to'plami (53 tekshiruv), to'lov callback to'plami (27 tekshiruv)

**Keyingi**

- [ ] **Mobil** (Flutter): buyurtmalar lentasi, arizalar, Anti-Leak banneri bilan chat, ish yuklash, portfolio, PRO/boost xaridi
- [ ] **Productionga tayyorlash:** rate limiting, haqiqiy pul yechish (hozir yechib olish sandbox jurnal yozuvi), Payme/Click fiskalizatsiya ma'lumotlari, yuklama testi, CI pipeline, ImageSharp yangilanishi

**Ma'lum cheklovlar (MVP uchun ataylab)**

- Moslashtirish va originallik tekshiruvi nomzodlar ma'lumotini xotiraga yuklaydi. Bu marketpleys MVP hajmida muammo emas (64-bitli hashlarni solishtirish juda arzon). Kattaroq hajmda dastlabki saralash SQL'ga, hash qidiruvi esa BK-tree yoki multi-index sxemaga ko'chiriladi.
- Zaxira rejimda rasm mazmuni tahlil qilinmaydi. Unda tech pack va uslub profillari faqat matnga tayanadi.
- Perceptual hash deyarli bir xil *rasmlarni* (qayta saqlash, o'lcham o'zgarishi, suv belgisi) aniqlaydi. U qayta chizilgan yoki jiddiy o'zgartirilgan dizaynlarni aniqlamaydi, rasm bo'lmagan topshiriqlar (PDF, DXF) esa hashlanmaydi.

---

## Uchinchi tomon litsenziyalari

- **SixLabors.ImageSharp** Six Labors Split License ostida (ochiq kodli loyihalar va yillik daromadi 1 mln AQSh dollaridan kam kompaniyalar uchun bepul). Loyiha **3.1.12** versiyada qolmoqda, chunki 3.2+ build vaqtida litsenziya kalitini talab qiladi. 3.1.x'dagi ma'lum zaifliklarning barchasi API hech qachon ishlatmaydigan kod yo'llarida: TIFF hech qachon dekodlanmaydi va kodlanmaydi, ICC metama'lumotlari o'tkazib yuboriladi, HistogramEqualization ishlatilmaydi (`backend/src/Modules/Portfolio/Imaging/SafeImageDecoding.cs`ga qarang; `Directory.Build.props`dagi istisnolar hujjatlangan va testlar bilan qoplangan). Litsenziya bo'yicha qaror qabul qilingach yangilang.
- **MinIO** AGPLv3 litsenziyasi ostida.
- **MediatR** 12.x versiyada mahkamlangan (Apache-2.0).
