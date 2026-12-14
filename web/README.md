# Fashire Web

Buyurtmachi va dizaynerlar uchun Next.js 15 (App Router, TypeScript, Tailwind CSS 4) veb ilova. Uslub moda jurnaliga o'xshaydi: krem fon, Playfair Display + Inter shriftlari, bitta bordo aksent rang.

```bash
npm install
cp .env.example .env.local     # NEXT_PUBLIC_API_URL=http://localhost:5000
npm run dev                    # http://localhost:3000
npm run build && npm start     # production
```

Backend `http://localhost:5000` da ishlab turishi kerak; to'liq yo'riqnoma loyiha ildizidagi README'da.

| Sahifa | Nima bor |
|---|---|
| `/` | Bosh sahifa |
| `/login` | Telefon + SMS kod, 1 klikda demo buyurtmachi / demo dizayner (dev OTP `12345`) |
| `/client/new` | Buyurtma matni + eskiz → AI tech pack → buyurtmani joylash (Top bilan) |
| `/orders/[id]` | AI tanlagan eng mos 3 dizayner, arizalar, ariza yuborish (dizayner), tech pack |
| `/designers/[id]` | Portfolio, AI teglar, uslub xulosasi, tasdiqlangan ishlar |
| `/contracts/[id]` | Escrow to'lov (Payme/Click sandbox), suv belgili preview, originallik tekshiruvi, komissiya, tasdiqlash / nizo |
| `/chat/[orderId]` | SignalR real-time chat, Anti-Leak ogohlantirishi |
| `/client` | Kabinet: bitimlar, buyurtmalar / buyurtmalar lentasi va arizalar |
