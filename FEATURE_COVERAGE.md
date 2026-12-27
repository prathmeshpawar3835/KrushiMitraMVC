# Feature coverage vs. the KrushiMitra specification

Legend: ✅ implemented + automated tests · 🟡 partial / logic tested but live service unverified · ⛔ not built.
Test totals at last run: 71 unit, 92 integration, all passing. See IMPLEMENTATION_PROGRESS.md for caveats.

| # | Area | Status | Notes |
|---|------|--------|-------|
| 3 | Stack / solution | 🟡 | net9.0 (not 10); Performance project added; no Playwright project |
| 4 | Competitor research | ⛔ | not written; no fabricated research |
| 5 | Marathi/Hindi/English | 🟡 | ~220 UI keys translated; generic-module field labels fall back to English; no PDF/SMS template translation |
| 6 | Design system | 🟡 | green theme, dark mode, responsive sidebar + bottom nav; no a11y audit |
| 7 | Roles & permissions | ✅ | dynamic matrix + editor, tested |
| 8 | Auth & onboarding | 🟡 | password login, lockout, sign-up for farmer, shop, trader, expert and equipment provider; no OTP/2FA/Google/forgot-password |
| 9 | Dashboard | 🟡 | finance/land KPIs and charts; weather/market only on their own pages |
| 10-11 | Farm, plot, crop | 🟡 | CRUD + plan limits; no maps, rotation, bahar workflow |
| 12 | Diary | 🟡 | list/duplicate/idempotent; voice entry via confirm screen |
| 13 | Spray | 🟡 | cost, stock, ledger, idempotency; no photos/PHI tracking |
| 14-15 | Fertilizer, irrigation | 🟡 | stock + ledger; no calendar |
| 16 | Finance | 🟡 | ledger, outstanding, filters; no OCR/budgets/cashbook |
| 17 | Labour | ✅ | attendance, wages, overtime, pending pay (no piece-rate/contractor screens) |
| 18 | Inventory | 🟡 | weighted-average cost, low stock; no transfers/barcode |
| 19 | Price comparison (agri shops) | ✅ | price per base unit, delivery, history, verified shops only, regulated-product rule |
| 20 | Weather | 🟡 | Open-Meteo client + advice rules tested; live call not verified; honest failure state |
| 21 | Market prices | 🟡 | data.gov.in client; parser tested; needs API key; target-price list (no push alerts) |
| 22-24 | Harvest, sales, P&L | 🟡 | working; no returns / trader ledgers |
| 25 | Loans / insurance | 🟡 | EMI, schedule, policies, expiry reminders; no claims |
| 26 | Soil / water tests | ✅ | generic module, range validation, tested |
| 27 | AI | 🟡 | smart search (records) ✅; voice parser ✅; provider chain, quota, safety filter, crop doctor implemented — **no provider keys here, live output unverified**; OCR ⛔ |
| 28 | SMS / notifications | 🟡 | in-app notifications (idempotent), SMS composer with consent + limit, never claims delivery; no gateway, WhatsApp, push |
| 29 | Farmer→trader marketplace | ✅ | listings, offers, orders, payments, isolation, phone gating |
| 30 | Equipment | ✅ | booking, overlap prevention, provider decisions; no online payment |
| 31 | Experts | ✅ | verified directory, private threads, consented report sharing; no online payment |
| 32 | Government schemes | 🟡 | admin-maintained list with source URL + last-updated; no seeded real schemes (would need verified data) |
| 33 | Livestock | ✅ | animals, milk, vet; plan-gated |
| 34-35 | Community, reviews | ✅ | reports, auto-hide, block, moderation, review-after-completion |
| 36 | Documents | 🟡 | validated upload, quota, private download, delete; no malware scanner |
| 37 | PWA / offline | 🟡 | manifest + SW + expense queue; browser behaviour unverified |
| 38 | Reports | 🟡 | crop P&L + CSV; browser print; no Excel/PDF |
| 39 | Subscriptions / Razorpay | 🟡 | plans, coupons, limits, HMAC verify + webhook tested; **no live Razorpay run** |
| 40 | Super Admin portal | 🟡 | users, roles, matrix, plans, audit, verify, moderation, tickets, coupons, integration status; no revenue dashboard |
| 41 | Security / privacy | 🟡 | isolation, CSRF, CSP, lockout, rate limit, upload checks, data export, account deletion; no encryption at rest, malware scan |
| 42 | Performance | 🟡 | measured locally up to 300 users (see progress file); 500/1000 not met |
| 43 | Database | 🟡 | precision, indexes, soft delete, concurrency token; no migrations |
| 44 | Testing | 🟡 | unit + integration + local load tester + JMeter plan (never run); no Playwright |
| 45 | Deployment | 🟡 | Dockerfile, compose, CI written, unverified |
| 46 | Help / support | ✅ | FAQ + support tickets + admin ticket queue |

| + | Udhari vahi (party credit book) | 🟡 | parties, given/received, balances, promised date, statement with browser print, WhatsApp/SMS reminder links (user presses send), typed/spoken draft with confirm; not built: two-party confirmation, UPI, offline queue, automatic reminders |
