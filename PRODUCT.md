# Product

<!-- impeccable:product-schema 1 -->

> Inferred from CLAUDE.md, the backend code and the user's redesign brief (the interview round was declined; the user asked to proceed). Items marked *(inferred)* await confirmation.

## Platform

web

## Users

- **Clients:** garment factories, brands and boutiques in Uzbekistan who need patterns (lekala), grading, sketches, tech packs or 3D samples made by a freelance fashion designer.
- **Designers:** freelance pattern makers, fashion and 3D designers who show a portfolio, apply to orders and get paid through escrow. Their main app is the Flutter mobile app; the web is where they are discovered.
- **Admin:** resolves disputes and watches commission income (web admin UI not built yet).
- Pitch context: the web app is shown to hackathon judges on a projector at 1440 and 1920 px *(stated by the user)*.

## Product Purpose

A guaranteed freelance marketplace for fashion design work: the client pays into escrow, the designer delivers a watermarked preview, money moves only after approval, and every completed job becomes a verified work in the designer's portfolio. Success: a client finds a designer with proven work of the exact kind needed and pays safely, without contacts leaking out of the platform.

## Positioning

Ranking by proven, platform-verified work rather than by advertising: AI reads the brief into a tech pack and matches it against designers' real portfolios; originality of delivered work is checked by perceptual hash before money moves.

## Operating Context

Client cabinet (order with AI tech pack, proposals, escrow contract, chat), public designer portfolios, Projects (portfolio works across all designers, verified works first) *(inferred: "Projects" = portfolio works)*. Payme / Click run in sandbox; SMS OTP is `12345` in dev.

## Capabilities and Constraints

- Backend: ASP.NET Core API at `localhost:5000` (do not modify for frontend work); CORS allows `localhost:3000`.
- Frontend: Next.js 15 App Router, TypeScript, Tailwind CSS 4 in `web/`.
- All user-facing copy in Uzbek (Latin script).
- Monetization (must stay accurate): commission 10% standard / 5% PRO; PRO 49 000 so'm/month; Top order 29 000 so'm / 7 days; designer boost 25 000 so'm / 7 days.
- Animations 150–350 ms, never slowing interaction; `prefers-reduced-motion` supported *(stated by the user)*.

## Brand Commitments

- Name: Fashire.
- Mood: fashionable, creative studio, not a "TZ"/form-template look *(stated by the user)*.
- Binding asset: white-silver satin wave image (`web/public/brand/satin-wave.jpg`, from the user's `Gemini_Generated_Image_ah80feah80feah80.jpeg`) as texture / decorative motif *(stated by the user)*.

## Evidence on Hand

- Seeded demo data: 8 designers, portfolio works with AI tags and style profiles, demo coat order. Seed portfolio images are abstract placeholders (coloured rectangles), not real fashion photos.
- No real testimonials, press, client logos or statistics exist: do not invent them.

## Product Principles

1. Proven work outranks promises: verified works lead every list.
2. The money path is always legible: who pays, what is held, what the designer receives.
3. AI shows its reasoning and says what is missing instead of inventing.
4. Contacts stay inside the platform; the guard explains itself politely.
