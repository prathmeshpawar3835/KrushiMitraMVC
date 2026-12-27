# KrushiMitra — Implementation Progress (honest status)

Last verified: 2026-12-18. `dotnet build` = 0 errors. **Unit tests 71/71, integration tests 92/92 pass** (`dotnet test`).
Not every one of the 50 sections of the specification is done; the "Not implemented" and "Unverified" lists below are authoritative.

## Environment notes / deviations
- Target is **net9.0**: only the .NET 9 SDK is installed here. Retarget to .NET 10 by changing `TargetFramework`.
- Docker and PostgreSQL are not installed here, so the Postgres/Docker files are **unverified**. Local dev and all tests use SQLite (`Database:Provider`). No EF migrations yet (dev uses `EnsureCreated`); generate them against Postgres before production.
- Delete `src/KrushiMitra.Web/krushimitra.dev.db*` after schema changes (dev database only).

## Implemented and covered by automated tests
**Platform:** Identity auth, lockout, login history, rate-limited auth, CSRF on every POST, security headers incl. CSP, 10 roles + editable permission matrix (Module x 12 actions, enforced server-side), multi-tenant isolation via global query filters (cross-tenant ids → 404, tested for many modules), soft delete, audit stamps, Marathi/Hindi/English resources, PWA shell.
**Farm ERP:** farms, plots, crops, diary, spray (stock deduction, one ledger entry), fertilizer, irrigation, labour (attendance, overtime, duplicate/overpayment guards, pay-pending), inventory (weighted-average cost), finance ledger (no double counting), harvest, sales, crop P&L + CSV (formula-injection guard), loans (EMI, schedule, interest-only expense), insurance, dashboard.
**Generic modules (`/m/{slug}`):** soil tests, water tests, livestock (animals, milk, vet; plan-gated), government schemes (global list, admin-only writes, source link + last-updated), support tickets. FK ownership checks block foreign-tenant ids.
**Marketplaces:** farmer→trader produce listings, offers, accept→order, order status rules, payments (overpayment rejected), phone revealed only after acceptance; agri-shop price comparison with price history and regulated-product licence rule; equipment booking with overlap prevention; expert directory (admin-verified only), consultation threads private to participants, farm report shared only with consent; reviews only after a completed interaction; community with reports (auto-hide at 3), blocking, admin moderation; admin verification of shops/experts.
**AI & intelligence:** smart search answered deterministically from the user's own records (mr/hi/en intent parser); voice-entry text parser with a mandatory confirm screen; AI provider chain (Gemini, OpenAI-compatible/Ollama) with per-plan monthly quota, prompt-injection hygiene, dose/tank-mix sanitiser and disclaimer; crop doctor (image magic-byte validation; **needs a vision-capable provider key to produce output**); AI history with delete.
**Integrations (logic verified, live calls not):** Open-Meteo weather client + rule-based advice (parser tested; no fake data on failure); data.gov.in mandi prices (shows "not configured" without a key; parser tested); Razorpay order/verify/webhook with HMAC-SHA256 verification and idempotent settlement (signature maths + webhook rejection tested); SMS composer (consent, daily limit, `sms:` link; statuses never claim delivery); idempotent reminder notifications.
**Subscriptions:** plan page, coupons (admin CRUD, price maths), plan-limit enforcement for farms and plots, storage quota, feature gates (Livestock, Voice, Weather, Market).
**Other:** documents upload (extension + magic-byte + 5 MB + quota, tenant-private storage, authorised download), privacy export (JSON) and password-confirmed account deletion, help/FAQ, admin integration-status page (no secrets shown).

## Measured performance (local, SQLite, Development build, load generator on the same machine)
`tests/KrushiMitra.Tests.Performance`, read-only page mix after one login per user, 15 s runs:
| Users | Req/s | p50 | p95 | p99 | Errors |
|---|---|---|---|---|---|
| 10 | 237 | 36 ms | 55 ms | 66 ms | 0 |
| 50 | 214 | 204 ms | 290 ms | 335 ms | 0 |
| 100 | 220 | 355 ms | 496 ms | 1102 ms | 0 |
| 300 | 53 | 1082 ms | 8413 ms | 9062 ms | 0 |
Throughput saturates near ~220 req/s on this laptop; at 300 simultaneous sign-ins latency degrades badly (password hashing and a single SQLite file). **The 500 and 1000-user targets were NOT met/measured.** JMeter plan `tests/jmeter/krushimitra.jmx` is written but never executed (JMeter not installed). Production-like numbers need PostgreSQL, a Release build and a separate load machine.

## Unverified / not run here
Service-worker registration and offline queue in a real browser; PostgreSQL and Docker; live Razorpay (order creation, checkout, real webhook); live AI providers and crop-doctor output; live Open-Meteo and data.gov.in calls; JMeter; Playwright E2E (not written).

## Not implemented (no code)
OCR bill scanner, WhatsApp and push notifications, server-side SMS gateway and OTP login, 2FA / Google login, Excel and PDF export (use browser print; Marathi PDF generation not built), cashbook/budget-vs-actual reports beyond P&L, tank-mix compatibility data, equipment/expert online payment, Hangfire/Redis/SignalR/OpenTelemetry, malware scanning of uploads, farm performance score page (calculator + tests exist, no UI), competitor research document, a11y audit, translated field labels for the generic modules (English fallback).

## Bugs found by tests and fixed
Farmer could reach Roles/Plans admin; SQLite decimal ORDER BY crash; tests silently sharing the dev DB; Devanagari area parsing in the voice parser (combining marks); `PlanService` missing from DI (caught by the new module tests).

## Sign-up and browser UI check (2026-12-18)
- Visitors can register as farmer, agri shop, trader, expert or equipment provider (fixed role whitelist; admin/staff roles are never self-service). New shops and experts stay hidden until an admin verifies them.
- Fixed: no customer role could buy a subscription (checkout required an admin permission); plans of another audience could be requested; broken "Market prices" menu link; links shown to roles that could not open them; phone header/bottom-bar overflow; desktop menu button; chart label wrapping; dark-mode contrast.
- `NavigationTests` follows every menu and page link for each demo role.
- **Looked at in the built-in browser only:** dashboard (desktop, phone, dark), sign-up, equipment, documents, subscription, SMS, soil-test form, shop workspace; Farms/Finance/Reports/Shops checked for phone overflow. Other screens were not visually reviewed; no real phone or other browser was used.
- **Still open:** much text on newer screens is hardcoded English, including enum values such as expense categories. The service worker logs a fetch error in the built-in browser.

## Udhari vahi (2026-12-20)
New tables `KhataParties`, `KhataEntries`; added to existing databases at startup without altering other tables. Kept separate from the farm finance ledger. Tested: balances, double submit, tenant isolation, worker denied, spoken draft not auto-saved, table upgrade.

## SQL Server (2026-12-20)
Database `KrushiMitraSaS` created on LocalDB from migration `InitialCreate` (nullable decimals now stored with 2 places). Integration tests 92/92 pass on SQL Server and on SQLite. The earlier "No EF migrations" note now applies only to Postgres/SQLite.
