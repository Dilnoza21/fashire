<div align="center">

# Fashire

**Фриланс-платформа для индустрии моды с безопасной сделкой (escrow) и ИИ, созданным специально для моды.**

*Moda dizaynerlari va buyurtmachilar uchun kafolatli frilans platformasi.*

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-SignalR_·_Hangfire-512BD4)
![PostgreSQL 16](https://img.shields.io/badge/PostgreSQL-16-4169E1?logo=postgresql&logoColor=white)
![Redis 7](https://img.shields.io/badge/Redis-7-DC382D?logo=redis&logoColor=white)
![Next.js 15](https://img.shields.io/badge/Next.js-15-000000?logo=nextdotjs&logoColor=white)
![Claude](https://img.shields.io/badge/AI-Claude_(structured_outputs_+_vision)-D97757)

</div>

---

Заказчики (швейные фабрики, бренды одежды, магазины) публикуют заказы. Дизайнеры (конструкторы, эскизисты, 3D-моделеры, специалисты по тех-пакам) откликаются, переписываются в чате и сдают работу. Деньги находятся на **escrow** до тех пор, пока заказчик не примет работу, а каждая завершённая сделка попадает в публичное портфолио дизайнера как **работа, подтверждённая платформой**.

Поверх этого ядра маркетплейса Fashire использует ИИ, который имеет смысл только в моде. Он превращает запрос в одно предложение в **черновик тех-пака**, определяет **стиль** дизайнера по изображениям портфолио, **подбирает** к каждому заказу дизайнеров, чьи реальные работы подходят лучше всего, и помечает сданные работы, похожие на **копию** чужой работы.

| Проблема рынка | Как её решает Fashire |
|---|---|
| Заказчики и фрилансеры не доверяют друг другу деньги | **Escrow.** Заказчик платит платформе (Payme / Click). Дизайнер сдаёт работу, а заказчик видит только **превью с водяным знаком в низком разрешении**. Деньги переводятся после подтверждения или автоматически через 5 дней, если заказчик не отвечает. |
| Контакты уходят с платформы, и платформа теряет сделку | **Чат Anti-Leak.** Телефоны, `@username`, ссылки, e-mail, номера карт и даже цифры, написанные словами, блокируются в реальном времени. Третье нарушение блокирует отправителя на 24 часа. |
| Портфолио нельзя доверять | **Подтверждённые работы (Verified Work).** Каждый подтверждённый контракт добавляет в портфолио дизайнера работу, подтверждённую платформой, и повышает его рейтинг навыков. |
| Заказчик не может написать внятное ТЗ | **ИИ тех-пак.** Свободный текст (и необязательный эскиз или фото) превращается в структурированный модный тех-пак с оценкой цены и списком того, чего ещё не хватает. |
| Поиск нужного специалиста занимает дни переписки | **ИИ-подбор дизайнеров.** Тех-пак заказа сравнивается с реальным портфолио каждого дизайнера, а ИИ выбирает топ-3 с объяснением. |
| Дизайны и лекала копируют | **Проверка оригинальности.** Перцептивный хэш каждой сданной работы сравнивается со всеми работами других дизайнеров на платформе. |

> [!NOTE]
> **Статус проекта.** **Бэкенд полностью готов** в рамках MVP и покрыт **99 unit-тестами** и **end-to-end набором из 53 проверок** (REST и настоящий SignalR-клиент). **Веб-приложение на Next.js** покрывает сценарий заказчика, ИИ-подбор, профили дизайнеров, escrow-контракты, чат и панель администратора (финансы, споры, журнал Anti-Leak); интерфейс на узбекском, русском и английском. Мобильное приложение на Flutter — следующий этап (см. [Дорожную карту](#дорожная-карта-и-известные-ограничения)).

## Содержание

1. [Демо для хакатона (60 секунд)](#демо-для-хакатона-60-секунд)
2. [Ключевые возможности](#ключевые-возможности)
3. [Архитектура](#архитектура)
4. [ИИ-подсистема](#ии-подсистема)
5. [Технологический стек](#технологический-стек)
6. [Быстрый старт](#быстрый-старт)
7. [Демо-аккаунты](#демо-аккаунты)
8. [Конфигурация](#конфигурация)
9. [Справочник API](#справочник-api)
10. [События реального времени (SignalR)](#события-реального-времени-signalr)
11. [Бизнес-правила](#бизнес-правила)
12. [Тестирование и проверка](#тестирование-и-проверка)
13. [Безопасность и защита данных](#безопасность-и-защита-данных)
14. [Структура репозитория](#структура-репозитория)
15. [Устранение неполадок](#устранение-неполадок)
16. [Дорожная карта и известные ограничения](#дорожная-карта-и-известные-ограничения)
17. [Лицензии сторонних компонентов](#лицензии-сторонних-компонентов)

---

## Демо для хакатона (60 секунд)

Сценарий питча полностью работает **без API-ключа**. У каждой ИИ-функции есть детерминированный резервный режим, поэтому демо не зависит от сети.

```bash
docker compose up -d                                  # PostgreSQL, Redis, MinIO
cd backend && dotnet run --project src/Host.Api       # миграции и демо-данные применяются автоматически
```

Во втором терминале:

```bash
cd scripts && npm install && node e2e-smoke.mjs --demo
```

**Сценарий:**

1. Заказчик (швейная фабрика «Ipak Yo'li») пишет одно предложение:
   *"Ayollar uchun kuzgi palto, oversize siluet, 42–52 o'lchamlar, 50 dona partiya. Lekala va gradatsiya kerak, texnologik karta bilan."*
   («Женское осеннее пальто, силуэт оверсайз, размеры 42–52, партия 50 штук. Нужны лекала и градация, с технологической картой.»)
2. `POST /api/orders/generate-tz` возвращает **черновик тех-пака**: тип изделия, силуэт, размерный ряд, объём партии, необходимые работы, сложность, оценку цены для рынка Узбекистана и пункты, которые дизайнеру ещё нужно уточнить. Можно приложить референсный эскиз или фото.
3. Заказ создаётся. `GET /api/orders/{id}/matches` возвращает **3 наиболее подходящих дизайнера**, у каждого оценка 0–100, обоснование на узбекском, совпавшие навыки и изображения работ.
4. В профиле дизайнера на первом месте видна **ИИ-сводка стиля**: ключевые слова стиля, типы изделий и техники.
5. В полном E2E дизайнер сдаёт копию работы другого дизайнера. Тогда заказчик и администратор видят **предупреждение «возможно, копия»**.

<details>
<summary><b>Реальный вывод консоли</b> (резервный режим, записан при проверке этого README; вывод на узбекском, как в продукте)</summary>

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

### Почему эти функции нельзя заменить Excel или Telegram

| ИИ-функция | Что делает | Почему не получится в Excel/Telegram |
|---|---|---|
| **Черновик тех-пака** | Свободный текст (и референсное изображение) → тип изделия, силуэт, ткани, размеры, партия, конструктивные детали, необходимые работы, сложность, оценка цены, недостающие данные | В Telegram заказчик пишет «нужно пальто», а дизайнер задаёт 10 вопросов. Здесь ИИ выдаёт структурированное ТЗ на языке моды и, ничего не выдумывая, говорит, чего не хватает. |
| **Профиль стиля (Vision AI)** | По каждому изображению портфолио определяет тип работы, изделие, силуэт, стиль и техники; строит сводку по дизайнеру (подтверждённые работы весят 2×) | В Excel у дизайнера нет «стиля», есть только слова, которые он сам о себе написал. Здесь стиль берётся из его реальных работ и заказов, подтверждённых платформой. |
| **Подбор дизайнеров** | Сравнивает тех-пак заказа с реальным портфолио каждого дизайнера; ИИ выбирает топ-3 с обоснованием | В Telegram-канале выигрывает самый громкий дизайнер. Здесь выигрывает доказанный опыт именно в этом типе изделия и виде работ. |
| **Проверка оригинальности** | Сравнивает перцептивный хэш сданного изображения со всеми работами других дизайнеров на платформе (узнаёт даже после изменения размера или наложения водяного знака) | Скопированное лекало или эскиз невозможно найти глазами среди тысяч работ. Здесь предупреждение появляется автоматически, ещё до перевода денег. |

**Без API-ключа (резервный режим)** тех-пак, профили стиля и подбор работают на ключевых словах и правилах. Референсные изображения и изображения портфолио сохраняются, но их **визуальное содержимое не анализируется**: используются только заголовки и описания. Проверка оригинальности вообще не зависит от ИИ и работает всегда.

---

## Ключевые возможности

### Ядро маркетплейса

- **Вход по телефону и SMS OTP**: адаптер Eskiz.uz или sandbox-код `12345`. JWT access-токены и одноразовые refresh-токены с ротацией.
- **Заказы и отклики.** Лента заказов с платным размещением **Top / SHOSHILINCH** (7 или 14 дней). Отклики PRO-дизайнеров показываются первыми. Бесплатный тариф — 5 откликов в месяц.
- **Escrow-контракты** на явной машине состояний: оплата → сдача → превью с водяным знаком → подтверждение / автовыплата / спор.
- **Превью с водяным знаком.** Оригиналы хранятся в закрытом бакете. До подтверждения заказчик видит копию ≤ 1200 px, JPEG q60 с диагональной сеткой `PREVIEW - PLATFORM ESCROW`. После подтверждения оригинал доступен по presigned URL на 15 минут.
- **Стратегии комиссии**: 10% на бесплатном тарифе, 5% для PRO, пересчитывается в момент выплаты. Журнал транзакций (`EscrowDeposit`, `EscrowRelease`, `CommissionFee`, …) лежит в основе финансовой панели администратора.
- **Подтверждённые работы.** Каждый подтверждённый контракт становится работой в портфолио с чистой миниатюрой и повышает балл навыков дизайнера.
- **Чат Anti-Leak** через SignalR (с резервным REST), журнал заблокированных сообщений для администратора и автоматическая блокировка на 24 часа.
- **Споры.** Администратор видит контракт, весь чат (включая заблокированные сообщения), оригинальный файл и предупреждение об оригинальности, затем выплачивает деньги дизайнеру или возвращает заказчику.
- **Платежи**: callbacks **Payme Merchant API** (JSON-RPC) и **Click SHOP-API**, идемпотентные и защищённые IP allow-list, плюс sandbox-адаптеры «в один клик».
- **Монетизация**: PRO-подписка, Top-заказы и продвижение дизайнеров; истечение сроков обрабатывает фоновая задача.

### Модный ИИ (рамки хакатона)

| Функция | Endpoint / триггер | Режим Claude | Резервный режим |
|---|---|---|---|
| **Черновик тех-пака** | `POST /api/orders/generate-tz` (текст + необязательное изображение в base64) | Structured output по строгой JSON-схеме; vision читает референсное изображение | Многоязычные правила по ключевым словам (узбекский / русский / английский) и регулярные выражения для размеров, количества и состава ткани |
| **Профиль стиля** | Загрузка в портфолио → задача Hangfire | Vision: тип работы, изделие, силуэт, 3–6 ключевых слов стиля, техники | Выводится из заголовка, описания и тегов |
| **Сводка стиля дизайнера** | `GET /api/designers/{id}` | Агрегируется из профилей отдельных работ, подтверждённые весят 2× | Та же агрегация |
| **Подбор дизайнеров** | `GET /api/orders/{id}/matches` | Детерминированный отбор → Claude переранжирует топ-10 → топ-3 с обоснованием | Детерминированный отбор → топ-3 с шаблонным обоснованием |
| **Проверка оригинальности** | Сдача работы → задача Hangfire | Не ИИ: 64-битный перцептивный хэш (dHash) | То же |

---

## Архитектура

### Контекст системы

```mermaid
flowchart LR
    subgraph Clients
        W["Next.js web<br/>(заказчики, дизайнеры)"]
        M["Flutter-приложение<br/>(дизайнеры, в планах)"]
        S["E2E-скрипты<br/>(Node + SignalR)"]
    end
    W & M & S -->|REST + JWT| API
    W & M & S -->|"SignalR /hubs/chat"| API
    subgraph API["Host.Api (ASP.NET Core, .NET 10)"]
        direction TB
        CTRL[Controllers · ChatHub · Swagger]
        MOD["Модули<br/>Identity · Portfolio · Jobs · Contracts<br/>Chat · Billing · AiAssistant"]
        HF[Hangfire server]
        CTRL --> MOD
        HF --> MOD
    end
    API --> PG[("PostgreSQL 16<br/>данные + Hangfire")]
    API --> RD[("Redis 7<br/>OTP · refresh-токены<br/>SignalR backplane · presence")]
    API --> S3[("MinIO (S3)<br/>public-previews<br/>private-deliverables")]
    API -.-> EXT["Payme · Click<br/>Eskiz.uz SMS<br/>Claude API"]
```

### Модульный монолит

Бэкенд — **модульный монолит**: одна разворачиваемая единица, каждая бизнес-возможность в отдельном проекте. Модуль владеет своими сущностями, конфигурациями EF Core, сервисами и обработчиками событий. Модули зависят только от базового `DbContext` (`db.Set<T>()`). `Host.Api` собирает конкретный `AppDbContext`, применяя конфигурации всех сборок модулей. В итоге есть единый unit of work в PostgreSQL (без распределённых транзакций), а границы модулей явно видны в графе проектов.

| Модуль | Чем владеет | Ключевые типы |
|---|---|---|
| **Identity** | Пользователи, профили дизайнеров, OTP, JWT, refresh-токены | `AuthService`, `OtpService`, `RefreshTokenStore`, `EskizSmsSender` / `SandboxSmsSender` |
| **Portfolio** | Работы портфолио, задача ИИ-тегирования, каталог, сводка стиля, хэширование изображений | `PortfolioAiTaggingJob`, `DesignerCatalogService`, `ImageHashService`, `AddVerifiedWorkHandler` |
| **Jobs** | Заказы, отклики, Top-продвижение, ИИ-подбор дизайнеров | `OrderService`, `ProposalService`, `DesignerMatchScorer`, `DesignerMatchingService` |
| **Contracts** | Жизненный цикл escrow, превью, споры, отзывы, оригинальность | `Contract`, `EscrowStateMachine`, `ContractPreviewJob`, `WatermarkService`, `OriginalityChecker` |
| **Chat** | Сообщения, фильтрация Anti-Leak, блокировки | `AntiLeakFilter`, `ChatService` |
| **Billing** | Платежи, журнал, комиссия, PRO, продвижение, callbacks провайдеров | `ICommissionStrategy`, `IPaymentGateway`, `PaymeMerchantService`, `ClickMerchantService` |
| **AiAssistant** | ИИ-адаптер, модный словарь, резервный движок | `IAiAssistant`, `ClaudeAiAssistant`, `KeywordAiAssistant`, `FashionVocabulary` |
| **Shared** | Общее ядро | `BaseEntity`, `Result<T>` / `Error`, интеграционные события, `IFileStorage`, `IJobScheduler`, `IRealtimeNotifier`, `Prices` |

### Паттерны проектирования

| Паттерн | Где используется |
|---|---|
| **Adapter** | `IPaymentGateway` → `PaymeSandboxAdapter`, `ClickSandboxAdapter`, `PaymeCheckoutAdapter`, `ClickCheckoutAdapter` · `ISmsSender` → `SandboxSmsSender`, `EskizSmsSender` · `IAiAssistant` → `ClaudeAiAssistant`, `KeywordAiAssistant`. При наличии реальных ключей адаптеры переключаются при запуске; больше ничего не меняется. |
| **Strategy** | `ICommissionStrategy` → `StandardCommission` (10%), `ProCommission` (5%); `CommissionCalculator` выбирает по PRO-статусу дизайнера на момент выплаты |
| **State** | `EscrowStateMachine`: явная таблица переходов. `Contract.TransitionTo` отклоняет недопустимые переходы с кодом `invalid_state`. |
| **Observer** | Уведомления MediatR. `ContractApprovedEvent` → Billing (баланс + журнал), Portfolio (подтверждённая работа + балл навыков), Jobs (заказ завершён). `PaymentCompletedEvent` → в зависимости от назначения: пополнение escrow, Top-заказ, PRO или продвижение. |
| **Result** | Сервисы возвращают `Result<T>` с типизированными `Error` (без исключений для бизнес-ошибок). `ResultExtensions` преобразует их в RFC 7807 `application/problem+json` с машиночитаемым `code`. |

### Жизненный цикл запроса: фоновая работа и согласованность

Медленные операции никогда не блокируют запрос. Загрузки сразу возвращают ответ (`aiStatus: "Pending"`, `previewStatus: "Processing"`). Затем задачи Hangfire, хранящиеся в PostgreSQL и автоматически повторяемые при ошибке, выполняют тяжёлую работу и отправляют событие SignalR.

```mermaid
sequenceDiagram
    autonumber
    participant D as Дизайнер
    participant API as ContractService
    participant S3 as MinIO
    participant HF as ContractPreviewJob (Hangfire)
    participant C as Заказчик
    D->>API: POST /api/contracts/{id}/submit (multipart)
    API->>S3: оригинал → private-deliverables
    API-->>D: 200 · status Submitted · previewStatus Processing
    API->>HF: enqueue(contractId, originalKey)
    HF->>S3: скачать оригинал
    HF->>HF: dHash + проверка оригинальности по другим дизайнерам
    HF->>HF: уменьшение + сетка водяного знака
    HF->>S3: preview.jpg → public-previews
    HF->>HF: PreviewReady · AutoReleaseAt = сейчас + 5 дней
    HF-->>C: SignalR ContractUpdated (после commit)
    HF-->>D: SignalR ContractUpdated (после commit)
```

**События отправляются только после commit.** `SignalRRealtimeNotifier` буферизует события, пока в `DbContext` есть несохранённые изменения. Он отправляет их по `SavedChanges` и отбрасывает по `SaveChangesFailed`, поэтому клиент, перечитывающий данные по событию, никогда не видит устаревшего состояния, а при откате ничего не отправляется. Задача превью защищена и от гонок: если дизайнер перезагрузил файл, пока задача работает, результат устаревшей задачи отбрасывается (`SetPreviewReady` проверяет ключ оригинала). При `Hangfire:Enabled=false` `InlineJobScheduler` выполняет задачи внутри процесса в собственном DI-scope.

### Модель данных (основные сущности)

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

Результаты ИИ хранятся в `jsonb`: тех-пак заказа (`StructuredTzJson`), `StyleProfileJson` каждой работы и `OriginalityWarningJson` контракта. Поэтому схема может развиваться без миграций, а всё, по чему делают запросы бизнес-правила, хранится в реляционных колонках. История схемы: `InitialCreate` → `BackgroundJobsPaymentsReviews` → `HackathonFashionAi`.

---

## ИИ-подсистема

### Принципы проектирования

1. **ИИ — адаптер, а не обязательная зависимость.** У `IAiAssistant` две реализации. `AiAssistantModule` регистрирует `ClaudeAiAssistant` только при заданном `Ai:AnthropicApiKey`. Сам `ClaudeAiAssistant` переключается на `KeywordAiAssistant` при отказе модели (`stop_reason == "refusal"`), таймауте или любой ошибке API. Запрос никогда не падает из-за ИИ.
2. **Только structured output.** Каждый вызов Claude использует `OutputConfig.Format = JsonOutputFormat { Schema = … }` с `additionalProperties: false` и перечислимыми значениями. Ответ всегда разбирается, а затем **очищается** по контролируемым словарям (`FashionVocabulary`, `FashionTags`): неизвестные виды работ отбрасываются, сложность ограничивается значениями `Oddiy | O'rta | Murakkab`, цены упорядочиваются и остаются положительными.
3. **Никаких выдуманных спецификаций.** Системные промпты требуют от модели возвращать `null` для всего, чего нет в тексте или на изображении, и записывать это в `missingInfo`. Резервный режим соблюдает тот же контракт.
4. **Единый предметный словарь.** `FashionVocabulary` (изделия, целевые группы, силуэты, ткани, конструктивные детали, виды работ, ключевые слова стиля, техники, ориентировочные рыночные цены) питает промпты и схемы Claude, правила распознавания резервного режима и ключи изделий в подборе. Поэтому оба режима говорят на одном языке, а их результаты взаимозаменяемы.
5. **Экономные настройки по умолчанию.** `Ai:Effort` по умолчанию `low`, так как это задачи извлечения и ранжирования.

```mermaid
flowchart TB
    REQ[Вызов сервиса] --> CFG{Есть API-ключ?}
    CFG -- нет --> KW[KeywordAiAssistant<br/>правила + словарь]
    CFG -- да --> CL[ClaudeAiAssistant<br/>structured output по JSON-схеме]
    CL --> OK{отказ / ошибка?}
    OK -- да --> KW
    OK -- нет --> SAN[Очистка по<br/>FashionVocabulary]
    SAN --> OUT["Типизированный результат + source<br/>(claude:model или keyword-fallback)"]
    KW --> OUT
```

Каждый результат содержит поле `source` (`claude:<model>` или `keyword-fallback`), поэтому и клиент, и оценщик всегда видят, какой движок его выдал.

### 1. Черновик тех-пака

`StructuredTz` (заголовок, резюме, результаты, нужные файлы, навыки, бюджет, срок, теги, открытые вопросы) расширен `TechPackDraft`:

| Поле | Значение |
|---|---|
| `garmentType`, `targetGroup`, `silhouette` | например `ayollar paltosi` (женское пальто) · `ayollar` · `oversize` |
| `fabrics[]` | `{ name, composition, purpose }`, где purpose: `asosiy mato` (основная ткань), `astar` (подкладка), `dublerin` (дублерин) или `qo'shimcha mato` (дополнительная ткань) |
| `sizeRange`, `quantity` | например `42–52`, `50` (или `null`, если не указано) |
| `constructionDetails[]` | воротник, рукава, карманы, застёжка, виды швов… |
| `requiredWork[]` | из набора: `eskiz` (эскиз), `lekala` (лекала), `gradatsiya` (градация), `tech-pack`, `3d-model`, `namuna-tikish` (пошив образца), `texnologik-karta` (технологическая карта) |
| `complexity`, `complexityReason` | `Oddiy` / `O'rta` / `Murakkab` (простая / средняя / сложная) с обоснованием в одно предложение |
| `estimatedPriceUzsMin/Max`, `priceReasoning` | рыночная оценка в сумах |
| `missingInfo[]` | что дизайнеру ещё нужно уточнить |

Необязательное референсное изображение передаётся в base64 (`imageBase64`, `imageContentType`: JPEG, PNG, WebP или GIF, ≤ 5 МБ; префикс `data:` URL тоже принимается). Оценка цены в резервном режиме — сумма ориентировочных цен по видам работ × коэффициент сложности (1.0 / 1.4 / 2.0), в виде диапазона −20% / +30% с округлением до 50 000 сумов.

### 2. Профиль стиля и сводка стиля дизайнера

Задача тегирования портфолио сохраняет для каждой работы `StyleProfile`: `workType` (`eskiz`, `lekala`, `3d`, `tech-pack` или `tayyor-mahsulot` — готовое изделие), `garmentType`, `silhouette`, 3–6 `styleKeywords` и `techniques`. `DesignerCatalogService.BuildStyleSummary` агрегирует их в блок `style` профиля: самые частые ключевые слова стиля, типы изделий, техники и виды работ. **Подтверждённые работы весят 2×**, поэтому то, что дизайнер реально сдал через escrow, перевешивает то, что он просто загрузил.

### 3. Подбор дизайнеров: двухэтапное ранжирование

```mermaid
flowchart LR
    O["Заказ<br/>тех-пак + теги"] --> R["MatchRequirement<br/>виды работ · теги · ключ изделия"]
    DB[("Все профили дизайнеров<br/>+ работы портфолио")] --> P
    R --> P["Этап 1: DesignerMatchScorer<br/>(детерминированный, покрыт unit-тестами)"]
    P -->|топ-10| A["Этап 2: IAiAssistant.RankDesignersAsync<br/>Claude переранжирует по стилю и лучшим работам"]
    A -->|топ-3| OUT["DesignerMatchDto<br/>оценка · обоснование · совпавшие навыки · ≤ 3 изображения"]
```

**Этап 1 (детерминированный отбор).** `DesignerMatchScorer` измеряет, какую часть работы по заказу дизайнер **действительно выполнял**:

| Сигнал | Баллы |
|---|---|
| Каждый требуемый вид работ, подтверждённый тегом портфолио (`lekala` ← `#lekala`/`#konstruktor`, …) | **18**, +7, если хотя бы одна такая работа подтверждена |
| Каждый другой тег заказа (`#ayollar`, `#ustki-kiyim`, …; не более 5) | **5**, +3, если подтверждена |
| Работы с тем же изделием (пальто ↔ пальто) | **12** + 2 за каждую работу (до 4) + 1 за каждую подтверждённую (до 4) |
| Изделие упомянуто только в специализации | 6 |
| Разрешение равенства | подтверждённые работы ×1.5 (до 5), рейтинг выше 3★ ×2, выполненные заказы ×0.5 (до 10), PRO +2 |

Дизайнер без релевантных работ получает 0 и исключается. `MatchScore` — доля от максимально возможного балла для данного заказа (0–99). Предметные доказательства весят на порядок больше, чем факторы разрешения равенства, поэтому **доказанный опыт всегда важнее популярности**.

**Этап 2 (ИИ-переранжирование).** Claude получает тех-пак и для каждого из 10 кандидатов совпавшие навыки, сводку стиля, типы изделий, техники, число подтверждённых работ, рейтинг и 3 самые релевантные работы. Он возвращает топ-3 с `matchScore` и обоснованием `reason` на узбекском, опирающимся только на переданные факты. ID в ответе проверяются по набору кандидатов. Если модель вернула меньше 3 корректных ID, недостающие места заполняет детерминированное ранжирование. **Резервный режим:** порядок этапа 1 и шаблонное обоснование из тех же фактов.

Доступ есть только у **владельца заказа и администраторов** (дизайнер получает `403`).

### 4. Проверка оригинальности (перцептивный хэш)

`ImageHashService` вычисляет **64-битный dHash**. Изображение уменьшается до 9×8 в оттенках серого, и каждый бит фиксирует, ярче ли пиксель своего правого соседа. Изменение размера, пересжатие и полупрозрачный водяной знак меняют лишь несколько бит; другой дизайн меняет примерно половину.

- Хэши сохраняются для **загрузок в портфолио**, **сид-работ**, **подтверждённых работ** и **сданных по контракту файлов** (в `bigint`; беззнаковые биты не преобразуются, а переинтерпретируются).
- При сдаче работы `OriginalityChecker` сравнивает хэш со всеми хэшами **других дизайнеров** (работы портфолио и файлы других контрактов). Ближайшее совпадение с **расстоянием Хэмминга ≤ 10** записывается в `originalityWarning` контракта (ID похожей работы, тип, заголовок, изображение, процент сходства, расстояние, сообщение).
- **Однотонные изображения** (диапазон яркости миниатюры < 12, например пустые листы) хэш не получают, поэтому никогда не «совпадают» друг с другом.
- Проверка **носит только предупреждающий характер**: она никогда не блокирует сдачу, а ошибки не пробрасываются, только логируются. Предупреждение показывается заказчику и в панели споров администратора.
- Сравнение — `popcount(a ^ b)` в памяти над 64-битными значениями; это дёшево даже для десятков тысяч работ.

---

## Технологический стек

| Слой | Технология | Версия |
|---|---|---|
| Runtime / API | ASP.NET Core, контроллеры, Swagger (Swashbuckle) | .NET 10 · Swashbuckle 10.3.1 |
| Хранение данных | PostgreSQL + EF Core (Npgsql), миграции, `jsonb` | PostgreSQL 16 · Npgsql EF 10.0.4 |
| Кэш / состояние | Redis: OTP-коды, refresh-токены, SignalR backplane, presence | Redis 7 · StackExchange.Redis |
| Объектное хранилище | MinIO (S3 API): публичные превью, закрытые файлы, presigned URL | Minio SDK 7.0.0 |
| Реальное время | SignalR-хаб `/hubs/chat` с Redis backplane | ASP.NET Core 10 |
| Фоновые задачи | Hangfire с хранилищем в PostgreSQL, панель `/hangfire` | Hangfire 1.8.25 · Hangfire.PostgreSql 1.21.1 |
| Доменные события | Уведомления MediatR | MediatR 12.5.0 |
| Изображения | Водяные знаки, миниатюры, перцептивный хэш, генерация заглушек | SixLabors.ImageSharp 3.1.12 · Drawing 2.1.7 |
| ИИ | Claude через официальный Anthropic C# SDK (structured outputs + vision) | Anthropic 13.20.0 |
| Платежи | Payme Merchant API (JSON-RPC 2.0), Click SHOP-API, sandbox-адаптеры | — |
| SMS | Адаптер Eskiz.uz, sandbox-адаптер | — |
| Веб | Next.js App Router, React, TypeScript, Tailwind CSS, SignalR-клиент | Next 15.5 · React 19.1 · Tailwind 4 |
| Тесты | xUnit (unit), Node E2E с настоящим SignalR-клиентом | xUnit 2.9.3 · Node 18+ |
| Инфраструктура | Docker Compose (PostgreSQL, Redis, MinIO, необязательный контейнер API) | — |
| Мобильное *(в планах)* | Flutter 3, Riverpod/BLoC, Dio, SignalR-клиент | — |

---

## Быстрый старт

### Требования

| Инструмент | Для чего нужен |
|---|---|
| Docker (Desktop или Engine) с Compose v2 | PostgreSQL, Redis, MinIO |
| [.NET 10 SDK](https://dotnet.microsoft.com/download) | Бэкенд (не нужен, если используете compose-профиль `api`) |
| Node.js 18+ | Веб-приложение и E2E-скрипты |

### 1. Инфраструктура

```bash
git clone https://github.com/Dilnoza21/fashire.git
cd fashire
cp .env.example .env          # необязательно: порты, учётные данные, образ MinIO
docker compose up -d          # PostgreSQL 16, Redis 7, MinIO
```

### 2. Backend API

```bash
cd backend
dotnet run --project src/Host.Api      # профиль Development → http://localhost:5000
```

При запуске API **применяет миграции EF Core** (с повторами, пока PostgreSQL поднимается), **создаёт бакеты MinIO** и идемпотентно **заполняет демо-данные**. Он стартует в sandbox-режиме (OTP `12345`, платежи в один клик, ИИ на ключевых словах), поэтому внешние аккаунты не нужны.

| URL | Назначение |
|---|---|
| http://localhost:5000/swagger | Swagger UI (нажмите **Authorize** и вставьте JWT) |
| http://localhost:5000/health | Проверка работоспособности (проверяет подключение к БД) |
| http://localhost:5000/hangfire | Панель Hangfire (только локальные запросы) |
| http://localhost:9001 | Консоль MinIO (`minioadmin` / `minioadmin123`) |
| `ws://localhost:5000/hubs/chat` | SignalR-хаб |

**Только контейнеры?** `docker compose --profile api up -d --build` собирает `backend/Dockerfile` (многоэтапная сборка SDK → ASP.NET runtime, пользователь без root, шрифты DejaVu для текста водяного знака) и запускает API на порту 5000 рядом с инфраструктурой.

**Телефоны и эмуляторы.** Launch-профиль слушает только `localhost`. Чтобы обращаться к API из локальной сети, запустите с `--no-launch-profile` (тогда используется `http://*:5000` из `appsettings.json`; установите `ASPNETCORE_ENVIRONMENT=Development` сами). Android-эмуляторы обращаются к хосту по `http://10.0.2.2:5000`; задайте `Minio__PublicBaseUrl=http://10.0.2.2:9000`, чтобы открывались и ссылки на превью.

### 3. Веб-приложение

```bash
cd web
npm install
npm run dev                   # http://localhost:3000
```

По умолчанию приложение обращается к `http://localhost:5000`. Чтобы указать другой адрес, создайте `web/.env.local` со строкой `NEXT_PUBLIC_API_URL=http://<host>:5000`. Production-сборка: `npm run build && npm start`. Политика CORS в API уже разрешает `localhost:3000`, loopback, локальную сеть (`192.168.*`, `10.*`) и Android-эмулятор, с credentials для SignalR.

| Маршрут | Что показывает |
|---|---|
| `/login` | Телефон + OTP, а также вход в один клик как **демо-заказчик** и **демо-дизайнер** (Nodira Yusupova) |
| `/client/new` | Текст заказа + необязательный эскиз → ИИ тех-пак → публикация (с необязательным Top) |
| `/orders/[id]` | Топ-3 дизайнера от ИИ, отклики, тех-пак; дизайнеры могут откликнуться |
| `/designers/[id]` | Портфолио, ИИ-теги, сводка стиля, подтверждённые работы |
| `/contracts/[id]` | Окно escrow-оплаты (Payme/Click sandbox), превью с водяным знаком, предупреждение об оригинальности, комиссия, подтверждение / спор |
| `/chat/[orderId]` | Чат SignalR в реальном времени с предупреждениями Anti-Leak |
| `/client` | Кабинет: контракты, заказы, отклики / лента заказов |

---

## Демо-аккаунты

Создаются при первом запуске. В sandbox-режиме OTP для **любого** номера — `12345`.

| Роль | Телефон | Профиль |
|---|---|---|
| Администратор | `+998900000001` | Споры, финансовая статистика, журнал Anti-Leak |
| Дизайнер (PRO) | `+998900000002` | Madina Karimova: PRO (комиссия 5%), продвигается |
| Дизайнер | `+998900000003` | Jasur Rahimov: бесплатный тариф (10%, 5 откликов в месяц) |
| Заказчик | `+998900000004` | Швейная фабрика «Ipak Yo'li»: сид-заказы, включая демо-заказ пальто |
| Заказчик | `+998900000005` | Магазин Nafis Brend |

**Дизайнеры витрины хакатона** (`+998900000011` … `+998900000016`); у каждого 3–4 работы в портфолио с ИИ-тегами, профилями стиля и перцептивными хэшами (часть подтверждена):

| Телефон | Дизайнер | Направление |
|---|---|---|
| `…011` | Nodira Yusupova | Конструктор верхней одежды (пальто, куртки, тренчи): лекала, градация, технологические карты |
| `…012` | Gulnora Saidova (PRO) | Свадебные и вечерние платья |
| `…013` | Shahlo Ergasheva | Детская одежда и школьная форма |
| `…014` | Timur Abdullayev (PRO) | 3D-моделер (CLO3D, Marvelous Designer) |
| `…015` | Dilfuza Karimova | Национальный стиль: атлас, адрас, зардози |
| `…016` | Bekzod Nazarov | Спортивная одежда и трикотаж |

Вход в один клик (только Development, `Auth:EnableDemoLogin=true`):

```bash
curl -X POST localhost:5000/api/auth/demo-login -H "Content-Type: application/json" -d '{"role":"Client"}'
# role: Client | Designer | Admin   (необязательный "phone" выбирает конкретного сид-пользователя)
```

Обычный сценарий: `POST /api/auth/send-otp {"phone":"+998901234567"}` → `POST /api/auth/verify-otp {"phone":"…","code":"12345","role":"Designer","fullName":"…"}`. Каждый вход возвращает `accessToken` (60 мин) и `refreshToken` (30 дней). `POST /api/auth/refresh` выдаёт новую пару и аннулирует старый токен; `POST /api/auth/logout` отзывает его.

---

## Конфигурация

Настройки находятся в `backend/src/Host.Api/appsettings.json`. Любую из них можно переопределить переменной окружения вида `Section__Key`. **Каждая внешняя интеграция необязательна**: пустой ключ выбирает sandbox-адаптер.

| Ключ | По умолчанию | Назначение |
|---|---|---|
| `ConnectionStrings__Postgres` | `Host=localhost;Port=5432;…` | PostgreSQL |
| `ConnectionStrings__Redis` | `localhost:6379` | Redis |
| `Jwt__Secret` | значение для разработки | **Замените в production** (запуск прерывается, если короче 32 символов) |
| `Jwt__AccessTokenMinutes` / `Jwt__RefreshTokenDays` | `60` / `30` | Срок жизни токенов |
| `Auth__EnableDemoLogin` | `true` только в Development | Демо-вход в один клик |
| `Sms__EskizEmail`, `Sms__EskizPassword` | пусто → sandbox | Eskiz.uz; если заданы, отправляются настоящие случайные OTP |
| `Payments__Payme__MerchantId`, `…__SecretKey` | пусто → sandbox | Реальный Payme checkout + ключ Merchant API |
| `Payments__Click__ServiceId`, `…__MerchantId`, `…__SecretKey` | пусто → sandbox | Реальный Click checkout + ключ подписи SHOP-API |
| `Payments__Payme__AllowedIps__0…`, `Payments__Click__AllowedIps__0…` | пусто → любой IP | IP/CIDR для callbacks провайдеров. **Задайте в production** (иначе при запуске пишется предупреждение). |
| `Ai__AnthropicApiKey` | пусто → резерв на ключевых словах | Включает Claude для тех-паков, профилей стиля и подбора |
| `Ai__Model` / `Ai__Effort` | `claude-opus-5-5` / `low` | Модель и effort (`low`, `medium`, `high`) |
| `Minio__Endpoint`, `Minio__PublicBaseUrl` | `localhost:9000` | Адрес хранилища; `PublicBaseUrl` — адрес, который видят браузеры и телефоны, presigned-ссылки подписываются именно для него |
| `Hangfire__Enabled` | `true` | При `false` задачи выполняются сразу внутри процесса |
| `Cors__Origins` | `localhost:3000`, `127.0.0.1:3000` | Дополнительные разрешённые origins |

Инфраструктурные переменные для Docker Compose (порты, учётные данные, `MINIO_IMAGE`, `API_PORT`, `MINIO_PUBLIC_URL`, `ANTHROPIC_API_KEY`) описаны в [`.env.example`](.env.example).

---

## Справочник API

Все endpoints интерактивно документированы в Swagger. Ошибки возвращаются в формате RFC 7807 (`application/problem+json`) с машиночитаемым `code`:

```json
{ "type": "text_too_short", "title": "Vazifani kamida 10 ta belgida yozing", "status": 400, "code": "text_too_short" }
```

Бизнес-ошибки соответствуют кодам статуса: валидация → 400, `forbidden` → 403, `not_found` → 404, конфликты вроде `invalid_state` или `already_applied` → 409, `proposal_limit` → 429, ошибка платежа → 402.

| Раздел | Endpoints | Доступ |
|---|---|---|
| **Auth** | `POST /api/auth/send-otp` · `verify-otp` · `demo-login` · `refresh` · `logout` · `GET /api/auth/me` | публичный / аутентифицированный |
| **Дизайнеры** | `GET /api/designers` (продвигаемые → PRO → навыки → рейтинг) · `GET /api/designers/{id}` (со сводкой стиля) · `GET /api/designers/{id}/reviews` · `PUT /api/designers/me` | публичный / Designer |
| **Портфолио** | `POST /api/portfolio` (multipart; ИИ-теги в фоне) · `GET /api/portfolio/designer/{id}` · `GET /api/portfolio/my` · `DELETE /api/portfolio/{id}` | Designer / публичный |
| **Заказы** | `POST /api/orders/generate-tz` · `POST /api/orders` (`makeUrgentTop`, `topDurationDays` 7/14) · `GET /api/orders` (лента, срочные первыми) · `GET /api/orders/my` · `GET /api/orders/{id}` · `POST /api/orders/{id}/boost-top` · `POST /api/orders/{id}/cancel` | Client / публичный |
| **ИИ-подбор** | `GET /api/orders/{id}/matches` | владелец заказа, Admin |
| **Отклики** | `POST /api/orders/{id}/proposals` · `GET /api/orders/{id}/proposals` (PRO первыми) · `GET /api/proposals/my` · `POST /api/proposals/{id}/accept` → контракт · `POST /api/proposals/{id}/reject` | Designer / Client |
| **Контракты** | `GET /api/contracts/my` · `GET /api/contracts/{id}` (включая `originalityWarning`) · `POST …/fund` · `POST …/submit` (multipart) · `POST …/approve` · `POST …/review` · `POST …/dispute` · `GET …/deliverable` (presigned URL) | участники |
| **Чат** | `GET /api/chat/conversations` · `GET /api/chat/presence?userIds=` · `GET /api/chat/{orderId}/messages?peerId=` · `POST /api/chat/messages` (резервный REST) | Client, Designer |
| **Биллинг** | `GET /api/billing/pricing` · `POST /api/billing/pro` · `POST /api/billing/designer-boost` · `POST /api/billing/withdraw` · `GET /api/billing/transactions` | Designer / аутентифицированный |
| **Callbacks провайдеров** | `POST /api/billing/payme` · `POST /api/billing/click/prepare` · `POST /api/billing/click/complete` | Payme / Click (IP allow-list) |
| **Админ** | `GET /api/admin/stats` · `GET /api/admin/disputes` · `GET /api/admin/disputes/{id}` · `POST /api/admin/disputes/{id}/resolve` · `GET /api/admin/blocked-messages` · `GET /api/admin/users` · `POST /api/admin/users/{id}/unmute` | Admin |

<details>
<summary><b>Пример:</b> сгенерировать тех-пак и получить подходящих дизайнеров</summary>

```bash
TOKEN=$(curl -s -X POST localhost:5000/api/auth/demo-login -H 'Content-Type: application/json' \
  -d '{"role":"Client"}' | jq -r .accessToken)

curl -s -X POST localhost:5000/api/orders/generate-tz \
  -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' \
  -d '{"text":"Ayollar uchun kuzgi palto, oversize siluet, 42–52 o'"'"'lchamlar, 50 dona partiya. Lekala va gradatsiya kerak, texnologik karta bilan."}'
```

Ответ (сокращён, резервный режим):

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

Передайте полученный объект как `structuredTz` в `POST /api/orders`, затем вызовите `GET /api/orders/{id}/matches`. Каждый элемент подбора имеет вид `{ designerId, fullName, isPro, matchScore, reason, matchedSkills, topWorkImageUrls, source }`.

</details>

### Интеграция с платёжными провайдерами

Платёжные endpoints принимают `{"provider": "payme" | "click"}`. В sandbox-режиме ответ сразу `Completed`. С реальными ключами ответ — `Pending` с `checkoutUrl`, а провайдер подтверждает платёж server-to-server:

- **Payme Merchant API** (`/api/billing/payme`, JSON-RPC 2.0): `CheckPerformTransaction`, `CreateTransaction`, `PerformTransaction`, `CancelTransaction`, `CheckTransaction`, `GetStatement`. Basic auth `Paycom:{key}`, суммы в тийинах, коды ошибок Payme (`-31001`, `-31003`, `-31007`, `-31008`, `-31050`, `-31051`, `-32504`…) и 12-часовой таймаут создания. Проведённый платёж нельзя отменить через Payme; возвраты идут через процедуру спора.
- **Click SHOP-API** (`/api/billing/click/prepare` и `/complete`, form-encoded): проверка MD5 `sign_string`, передача `merchant_prepare_id` туда и обратно, коды ошибок Click (`-1`, `-2`, `-4`, `-5`, `-6`, `-9`).
- Оба **идемпотентны** (повторный callback никогда не применяет покупку дважды) и проверяют IP вызывающей стороны по `AllowedIps`. За reverse proxy учитывается `X-Forwarded-For`.

---

## События реального времени (SignalR)

Подключайтесь к `/hubs/chat?access_token=<JWT>`. Счётчики presence хранятся в Redis, backplane тоже Redis, поэтому оба работают на нескольких экземплярах API.

| Направление | Имя | Данные |
|---|---|---|
| клиент → сервер | `SendMessage` | `{ orderId, receiverId?, content }` |
| клиент → сервер | `Typing` | `(orderId, receiverId)` |
| сервер → получатель | `ReceiveMessage` | сообщение |
| сервер → отправитель | `MessageSent` | `{ message, delivered: true }` |
| сервер → отправитель | `MessageBlocked` | `{ message, delivered: false, warning, violationCount, mutedUntil }` |
| сервер → обе стороны | `ContractUpdated` | `{ contractId, orderId, status, previewStatus }` (перечитайте `GET /api/contracts/{id}`) |
| сервер → дизайнер | `PortfolioItemUpdated` | работа портфолио (ИИ-теги и стиль готовы) |
| сервер → плательщик | `PaymentCompleted` | `{ transactionId, purpose, amount, provider, referenceId }` |

Чат открывается между владельцем заказа и любым дизайнером, откликнувшимся на него. Anti-Leak действует, пока контракт между сторонами не перейдёт в **Approved**. Заблокированные сообщения сохраняются с `IsBlocked = true` для журнала администратора и никогда не доставляются.

---

## Бизнес-правила

### Монетизация

Цены заданы в одном месте (`Shared/Payments/Money.cs`) и доступны через `GET /api/billing/pricing`.

| Доход | Плательщик | Цена | Правило |
|---|---|---|---|
| Комиссия со сделки | Дизайнер | **10%** (бесплатный) · **5%** (PRO) | При выплате: `Commission = Total × Rate`, `DesignerNet = Total − Commission`; ставка берётся из PRO-статуса **на момент выплаты** |
| PRO-аккаунт | Дизайнер | **49 000 сум / 30 дней** | Комиссия 5%, неограниченные отклики (бесплатно: 5 в месяц), отклики показываются первыми |
| Top-заказ | Заказчик | **29 000 сум / 7 дней** · 58 000 / 14 дней | Бейдж `SHOSHILINCH` (срочно), верх ленты заказов |
| Продвижение дизайнера | Дизайнер | **25 000 сум / 7 дней** · 50 000 / 14 дней | Верх каталога дизайнеров |

Спецификация задаёт цену только для 7-дневной рекламы; 14-дневная установлена ровно в 2×. Досрочное продление PRO или продвижения **продлевает** текущий период, а ежечасная задача Hangfire снимает истёкшие флаги.

### Жизненный цикл escrow

```mermaid
stateDiagram-v2
    [*] --> AwaitingFunding: заказчик принимает отклик
    AwaitingFunding --> Funded: платёж Payme / Click подтверждён
    Funded --> Submitted: дизайнер загружает работу (задача превью)
    Submitted --> Submitted: повторная загрузка
    Submitted --> Approved: заказчик подтверждает / автоматически через 5 дней
    Funded --> Disputed
    Submitted --> Disputed
    Disputed --> Approved: админ → дизайнеру
    Disputed --> Refunded: админ → заказчику
    Approved --> [*]
    Refunded --> [*]
```

- **Сдача.** Оригинал попадает в закрытый бакет; до завершения задачи `previewStatus` равен `Processing`. Файлы, не являющиеся изображениями (PDF, лекала в DXF…), получают сгенерированную карточку-заглушку с тем же водяным знаком. Заказчик может подтвердить работу только после того, как превью станет `Ready`.
- **Подтверждение.** Применяется комиссия, чистая сумма зачисляется на `AvailableBalance`, создаются записи журнала. Чистая миниатюра 800 px становится **подтверждённой работой** (с перцептивным хэшем сданного файла), `CompletedOrdersCount` и `SkillScore` растут, заказ становится `Completed`.
- **Оригинальный файл.** Доступен заказчику только после подтверждения, по **presigned URL на 15 минут**. Дизайнер и администраторы (для споров) имеют доступ всегда.
- **Автовыплата.** Ежечасная задача Hangfire подтверждает контракты в статусе `Submitted`, у которых истёк `AutoReleaseAt` (превью готово + 5 дней). Открытие спора останавливает отсчёт.
- **Оценка.** После подтверждения заказчик может один раз оценить дизайнера (1–5 звёзд + комментарий).

### Фильтр Anti-Leak

`AntiLeakFilter` — чистая функция на source-generated скомпилированных регулярных выражениях над текстом в нормализации NFKC; укладывается в бюджет 50 мс с большим запасом.

| Правило | Примеры блокировки |
|---|---|
| `phone` | `+998 90 123 45 67`, `901234567`, `(90) 123-45-67` |
| `card` | последовательности из 13–19 цифр, `8600…`, `9860…`, `5614…` |
| `username` | `@madina_design`, `@ user` |
| `link` | `http(s)://`, `www.`, `t.me`, `instagram.com`, `site.uz` |
| `email` | `name@gmail.com` |
| `messenger` | `telegramga yozing`, `WhatsApp`, `инстаграм` |
| `spelled_phone` | `to'qson bir bir ikki uch to'rt…`, `девять ноль один…` |

Цены разрешены: `1 500 000 so'm`, `2.000.000`, `1500000 сум`. Каждое третье нарушение блокирует отправителя на 24 часа; администратор может снять блокировку и обнулить счётчик.

---

## Тестирование и проверка

```bash
# Unit-тесты (99)
cd backend && dotnet test

# End-to-end против запущенного API в режиме Development (53 проверки; повторный запуск безопасен)
cd scripts && npm install
node e2e-smoke.mjs                      # или: node e2e-smoke.mjs http://localhost:5000
node e2e-smoke.mjs --demo               # только демо хакатона (тех-пак → заказ → подбор → стиль)

# Callbacks Payme / Click против второго экземпляра API с тестовыми ключами мерчанта (27 проверок)
# Запустите его так:
#   Urls=http://localhost:5001 Payments__Payme__MerchantId=test-merchant Payments__Payme__SecretKey=payme-test-key \
#   Payments__Click__ServiceId=777 Payments__Click__MerchantId=888 Payments__Click__SecretKey=click-test-key
node payment-callbacks.mjs http://localhost:5001
```

**Покрытие unit-тестами** (`backend/tests/Fashire.UnitTests`, xUnit):

| Тестовый класс | Что гарантирует |
|---|---|
| `AntiLeakFilterTests` | Каждое правило утечки, обычные сообщения и цены, которые *не* должны блокироваться, бюджет 50 мс |
| `BusinessRulesTests` | Стратегии комиссии (включая истёкший PRO), таблица переходов escrow, лимиты откликов, продление PRO, блокировка на 24 часа, резервный ИИ на ключевых словах |
| `PaymentsAndRatingTests` | Подписи Click, аутентификация Payme и ошибки JSON-RPC, IP allow-list (включая CIDR), скользящий средний рейтинг, цены рекламы на 7/14 дней и продление продвижения |
| `WatermarkServiceTests` | Уменьшение до 1200 px (без увеличения), наложение водяного знака, карточки-заглушки для не-изображений, TIFF и повреждённых файлов |
| `TechPackTests` | Демо-заказ превращается в тех-пак; для расплывчатых запросов ничего не выдумывается; распознавание изделия и целевой группы; назначение и состав ткани; совпадение ключевых слов только с начала слова; масштабирование цены |
| `StyleProfileTests` | Двойной вес подтверждённых работ в сводке стиля, вывод стиля по ключевым словам, резервное тегирование изображений с профилем стиля |
| `DesignerMatchingTests` | Для пальто конструктор верхней одежды обходит эскизиста платьев; подтверждённая > загруженной самостоятельно; одна лишь популярность никогда не выигрывает; бонусы только разрешают равенство; резерв по специализации; обоснования резервного ранжирования |
| `ImageHashTests` | Одинаковые → расстояние 0; с изменённым размером → ≤ 4; превью с водяным знаком → ≤ 10; разные дизайны → > 20; однотонные изображения и не-изображения хэш не получают; хранение в `bigint` обратимо |

**E2E-набор** (`scripts/e2e-smoke.mjs`) работает с настоящим API через REST и настоящий SignalR-клиент. Он запускает демо хакатона, затем проверяет регистрацию по OTP, ротацию refresh-токена и выход, presence в SignalR, ИИ ТЗ, заказ с 14-дневным Top, отклики (PRO первыми), блокировку телефона, Telegram и номера карты через REST и хаб, задержку доставки в реальном времени, загрузку в портфолио с фоновым тегированием, пополнение escrow, сдачу с превью от Hangfire, подтверждение с комиссией 5%, баланс дизайнера, подтверждённую работу, presigned-ссылку на оригинал и оценку. Затем проводится спор, в котором дизайнер сдаёт **копию работы другого дизайнера**: предупреждение об оригинальности доходит и до заказчика, и до администратора, а администратор возвращает деньги. В конце проверяются 14-дневное продвижение дизайнера, финансовая статистика администратора и задержка REST.

**Проверка этого README.** На ветке `hackathon-ai`: `dotnet build` (0 ошибок), `dotnet test` (**99/99 пройдено**), `node e2e-smoke.mjs` (**53/53 проверки**, два запуска подряд), `node e2e-smoke.mjs --demo` (6/6), `npm run build` и `npm run lint` в `web/` (без замечаний). В этом прогоне доставка сообщения через хаб заняла **5 мс** (цель < 1 с), REST в среднем **3.9 мс**, **p95 8.0 мс** на 90 запросах (цель < 300 мс). Это однопользовательские smoke-замеры на локальном стеке, а не нагрузочный тест.

---

## Безопасность и защита данных

| Аспект | Меры |
|---|---|
| Аутентификация | Короткоживущие JWT access-токены (60 мин). Непрозрачные refresh-токены одноразовые и ротируются при каждом обновлении; **хранится только хэш SHA-256** (Redis). |
| Злоупотребление OTP | TTL 5 минут, 30 секунд до повторной отправки, не более 5 попыток проверки |
| Авторизация | Ролевая модель (`Client`, `Designer`, `Admin`) на каждом контроллере плюс проверки владения ресурсом в сервисах (например, подбор видит только владелец заказа; контракт — только его участники) |
| Конфиденциальность файлов | Оригиналы остаются в закрытом бакете и выдаются только по presigned URL на 15 минут после подтверждения. Заказчики видят превью с водяным знаком в низком разрешении. |
| Недоверенные изображения | Единый защищённый декодер для всех загрузок: только JPEG/PNG/WebP/GIF/BMP, только первый кадр, **метаданные пропускаются** (ICC не разбирается; EXIF/GPS тоже удаляются). От каких уязвимостей ImageSharp это защищает — см. [Лицензии сторонних компонентов](#лицензии-сторонних-компонентов). |
| Лимиты загрузки | Изображения портфолио ≤ 10 МБ, сдаваемые файлы ≤ 50 МБ, референсные изображения ≤ 5 МБ, тело запроса ≤ 60 МБ |
| Платёжные callbacks | Проверка подписи / Basic-auth, идемпотентность, IP/CIDR allow-list, поддержка `X-Forwarded-For` |
| Конфигурация | Запуск прерывается, если `Jwt:Secret` короче 32 символов. Демо-вход включён только в Development. |
| Размещение данных | Все персональные данные остаются в собственных PostgreSQL и MinIO развёртывания. В production размещайте их в Узбекистане в соответствии с *Законом о персональных данных* (см. спецификацию в `docs/`). |

---

## Структура репозитория

```text
fashire/
├── docker-compose.yml              # PostgreSQL 16, Redis 7, MinIO (+ необязательный профиль "api")
├── .env.example                    # образец переменных инфраструктуры и бэкенда
├── CLAUDE.md                       # исходное техническое задание (на узбекском)
├── docs/                           # спецификация (ТЗ) в PDF
├── scripts/
│   ├── e2e-smoke.mjs               # E2E: REST + настоящий SignalR-клиент + задержки; --demo для питча
│   └── payment-callbacks.mjs       # тесты merchant callbacks Payme / Click
├── web/                            # приложение Next.js 15 (App Router, TypeScript, Tailwind 4)
│   └── src/
│       ├── app/                    # login, client, orders/[id], designers/[id], contracts/[id], chat/[orderId]
│       ├── components/             # карточка подбора, лист тех-пака, окно оплаты, кольцо оценки…
│       └── lib/                    # API-клиент (тихое обновление токена), хранилище сессии, типы
└── backend/
    ├── Dockerfile                  # многоэтапная сборка, runtime без root
    ├── Directory.Build.props       # общие настройки сборки, задокументированные исключения аудита NuGet
    ├── Fashire.slnx
    ├── src/
    │   ├── Host.Api/               # Program.cs, контроллеры, ChatHub, presence, Hangfire, сидеры, миграции
    │   ├── Shared/                 # BaseEntity, Result<T>, интеграционные события, абстракции хранилища/задач/realtime, цены
    │   └── Modules/
    │       ├── Identity/           # пользователи, профили дизайнеров, OTP (адаптер Eskiz), JWT, refresh-токены
    │       ├── Portfolio/          # загрузки, задача ИИ-тегирования, каталог + сводка стиля, подтверждённые работы, хэширование
    │       ├── Jobs/               # заказы, ТЗ/тех-пак, Top, отклики, Matching/ (scorer + сервис)
    │       ├── Contracts/          # машина состояний escrow, задача превью, водяной знак, оригинальность, споры, отзывы
    │       ├── Chat/               # AntiLeakFilter + ChatService
    │       ├── Billing/            # шлюзы, merchant-сервисы Payme/Click, стратегии комиссии, журнал
    │       └── AiAssistant/        # IAiAssistant, адаптер Claude, резерв на ключевых словах, FashionVocabulary
    └── tests/Fashire.UnitTests/    # xUnit (99 тестов)
```

---

## Устранение неполадок

| Симптом | Решение |
|---|---|
| `password authentication failed for user "postgres"` | Порт 5432 занят локальным PostgreSQL. Укажите `POSTGRES_PORT=5433` в `.env`, выполните `docker compose up -d` и запустите API с `ConnectionStrings__Postgres=Host=localhost;Port=5433;Database=fashion_mvp_db;Username=postgres;Password=postgres123`. |
| `pull access denied for minio/minio` | MinIO больше не публикует community-образы в Docker Hub. Compose по умолчанию использует `cgr.dev/chainguard/minio:latest`; если этот реестр недоступен, переопределите образ через `MINIO_IMAGE=` в `.env`. |
| На превью полосы вместо текста | На хосте нет шрифтов (облегчённые Linux-образы). Установите пакет шрифтов, например `fonts-dejavu-core`; Dockerfile API уже это делает. |
| Ссылки на превью из контейнера API не открываются | `Minio__PublicBaseUrl` должен быть доступен из браузера или телефона (по умолчанию `http://localhost:9000`; задайте `MINIO_PUBLIC_URL` в `.env`). |
| `localhost:5000` отклоняет подключения из Node или браузера | Убедитесь, что порт 5000 не занят. С `--no-launch-profile` API слушает `http://*:5000` (IPv4 и IPv6). |
| Веб-приложение пишет «Server bilan aloqa yo'q» (нет связи с сервером) | API не запущен, или `NEXT_PUBLIC_API_URL` в `web/.env.local` указывает на неверный хост. |
| `source` всегда `keyword-fallback` | Не задан `Ai__AnthropicApiKey`, или вызов API завершился ошибкой (ищите в логах `Claude … failed, using …`). |

---

## Дорожная карта и известные ограничения

**Сделано**

- [x] Инфраструктура (Docker Compose), sandbox-адаптеры для платежей, SMS и ИИ
- [x] Бэкенд: аутентификация с ротацией refresh-токенов, портфолио + ИИ-теги, заказы + ИИ ТЗ, отклики, чат Anti-Leak, escrow + водяной знак, комиссия, PRO и продвижение (7/14 дней), споры, оценки, задачи Hangfire, демо-данные
- [x] Callbacks Payme Merchant API и Click SHOP-API, Redis SignalR backplane и presence, Dockerfile для API
- [x] Модный ИИ: черновики тех-паков (текст + референсное изображение), Vision-профили стиля, двухэтапный подбор дизайнеров, проверка оригинальности перцептивным хэшем
- [x] Веб (Next.js 15): демо-вход, форма заказа с ИИ тех-паком и опцией Top, ИИ-подбор, отклики, портфолио дизайнера со сводкой стиля, escrow-контракт (окно оплаты, превью с водяным знаком, оригинальность, комиссия, подтверждение/спор), чат Anti-Leak в реальном времени, кабинет, панель администратора (финансовые карточки, разбор споров, журнал Anti-Leak, снятие блокировки), интерфейс UZ/RU/EN, навигация по ролям
- [x] Unit-тесты (99), E2E smoke-набор (53 проверки), набор тестов платёжных callbacks (27 проверок)

**Дальше**

- [ ] **Мобильное приложение** (Flutter): лента заказов, отклики, чат с баннером Anti-Leak, загрузка работ, портфолио, покупка PRO/продвижения
- [ ] **Подготовка к production:** rate limiting, реальные выплаты (сейчас вывод средств — sandbox-запись в журнале), фискальные данные Payme/Click, нагрузочный тест, CI-пайплайн, обновление ImageSharp

**Известные ограничения (осознанные для MVP)**

- Подбор и проверка оригинальности загружают данные кандидатов в память. В масштабе MVP маркетплейса это не проблема (сравнение 64-битных хэшей очень дешёвое). При большем масштабе предварительный отбор переносится в SQL, а поиск по хэшам — в BK-дерево или схему с мульти-индексом.
- В резервном режиме содержимое изображений не анализируется. Тогда тех-паки и профили стиля опираются только на текст.
- Перцептивный хэш выявляет почти одинаковые *изображения* (пересохранение, изменение размера, водяной знак). Он не выявляет перерисованные или существенно изменённые дизайны, а файлы, не являющиеся изображениями (PDF, DXF), не хэшируются.

---

## Лицензии сторонних компонентов

- **SixLabors.ImageSharp** распространяется по Six Labors Split License (бесплатно для open source и компаний с годовой выручкой менее 1 млн долларов США). Проект остаётся на версии **3.1.12**, поскольку 3.2+ требует лицензионный ключ при сборке. Все известные уязвимости 3.1.x находятся в путях кода, которые API никогда не выполняет: TIFF никогда не декодируется и не кодируется, ICC-метаданные пропускаются, HistogramEqualization не используется (см. `backend/src/Modules/Portfolio/Imaging/SafeImageDecoding.cs`; исключения в `Directory.Build.props` задокументированы и покрыты тестами). Обновите после принятия решения о лицензии.
- **MinIO** распространяется по лицензии AGPLv3.
- **MediatR** зафиксирован на версии 12.x (Apache-2.0).
