# Project scope – Toast-OASIS Integration Gateway

> Single source of truth for scope, phases, decisions (D-xx) and open items (O-xx).
> Final scope approver: **Charline Padgett (ECL)**. Any scope change needs her approval.

## 1. Problem
ECL Entertainment is moving the food & beverage outlets at The Nash Casino (and later possibly its
Kentucky property) to Toast POS. Casino players hold balances in Aristocrat OASIS – points earned through
gameplay and comp dollars awarded by the casino – and expect to check and spend them at F&B outlets, as
they did with the previous POS (InfoGenesis/Agilysys).

Toast has no native connection to OASIS: staff cannot look up a player, see points or comp balances, or
charge a check against them, and every value spent or refunded must be posted back to OASIS accurately and
never paid out as cash. Doing this manually is slow at the counter, error-prone, hard to audit and
impossible for Finance to reconcile reliably.

## 2. Solution
The **Toast-OASIS Integration Gateway**, a .NET 10 (LTS) / ASP.NET Core service that connects Toast POS to
Aristocrat OASIS through the nConnect API, delivered as a custom Toast integration requested by ECL.

- **Toast calls the gateway** (Toast is the client): loyalty integration for lookup and balances,
  tender integration for paying with the alternate payment types "Player Points" and "Player Comps".
- The gateway validates each payment against item eligibility, player balance and the OASIS daily limit,
  posts debits and credits to OASIS without duplicates, and keeps a ledger linking every Toast
  transaction to its OASIS posting.
- A nightly reconciliation compares Toast, the ledger and OASIS for Finance.
- On-prem in the casino DMZ (Windows Server + IIS, PostgreSQL), published to Toast through the casino
  reverse proxy / WAF and firewall, reaching nConnect directly on the internal network.
- All rules configurable per property from an admin page.

**Outcome:** fast checkout for staff, players can use casino benefits at F&B outlets, and ECL gets a
fully traceable record of every point and comp dollar.

## 3. Properties
| Property | Rollout | Daily comp limit (in OASIS) | Player lookup |
|---|---|---|---|
| The Nash Casino (New Hampshire) | Phase 1 (pilot outlet first) | $500 | Card swipe |
| Kentucky property | Later phase (O-12) | $300 | Card swipe + keyed account number |

Limits and alcohol rules differ by jurisdiction, so every rule is per-property configuration.

## 4. Use-case catalogue
| UC | Name | Phase | Status | Doc |
|---|---|---|---|---|
| UC-01 | Player lookup, balance inquiry and validation | 1 | In scope – must have | `use-cases/UC-01-player-lookup.md` |
| UC-02 | Pay with points | 1 | In scope | `use-cases/UC-02-pay-with-points.md` |
| UC-03 | Pay with comp dollars | 1 | In scope | `use-cases/UC-03-pay-with-comps.md` |
| UC-04 | Refunds and voids | 1 | In scope | `use-cases/UC-04-refunds-voids.md` |

## 5. Phases
| Phase | Scope | Exit criteria |
|---|---|---|
| 0 – Feasibility | Toast sandbox and nConnect test access; Phase 0 confirmations with Toast, Aristocrat and ECL | End-to-end Toast sandbox → gateway → nConnect test (LOYALTY_INQUIRE + TENDER_REDEEM), < 500 ms average |
| 1 – Core player tenders | UC-01 to UC-04, per-property rules, ledger, reconciliation, admin page, observability, on-prem hosting, CI/CD; pilot outlet at The Nash | Agreed Toast test cases pass; ECL UAT sign-off (Charline Padgett) |
| 2 – Kentucky property | Kentucky property onboarding (O-12) | Finance sign-off on reports; property configuration validated |

Delivery target for Phase 0 + Phase 1: **about 10 weeks**.

## 6. Phase 1 components (cross-cutting)
| Component | Summary |
|---|---|
| Loyalty endpoint | `POST /toast/loyalty`, Toast Loyalty API 1.1.0 (UC-01) |
| Tender endpoint | `POST /toast/tender`, Toast Tender API 0.1.0 (UC-01 to UC-04) |
| Orders webhook receiver | `POST /toast/webhooks/orders`; HMAC-SHA256 Toast-Signature; 2xx < 2 s; persist then process; dedupe on event `guid`; upsert by order GUID; Toast retries only after 5 and 10 min, so Orders API polling is the safety net; signature timestamp per O-27 |
| Transaction dispatcher | One handler per Toast transaction type; tender kind by alternate payment type GUID; LOYALTY_SIGNUP always declined (D-20) |
| Ledger (PostgreSQL / EF Core) | Toast GUIDs ↔ OASIS transaction IDs, per-item allocations, status (PENDING / POSTED / REVERSED / FAILED / REJECTED), rejection reason (e.g. PIN_PROTECTED), audit |
| Idempotency | Toast key: Transaction-GUID + Type + tenderIdentifier; nConnect: `isidempotent=true` + ExternalTransactionId (≤ 20 chars) |
| nConnect client | OAuth2 password-grant token in memory, background renewal; player search, profile, balances, PointsPerDollar, gaming date, idempotent postings, transaction queries |
| Resilience (Polly v8) | Retries with jitter, POST retry only when idempotent, ~2 s timeout, circuit breaker, separate bulkhead for background jobs |
| Toast API client + reference-data sync | Authentication, Configuration, Menus V2, Restaurants, Orders APIs (D-26); stored in PostgreSQL; nightly or webhook refresh |
| Mapping & rules engine | Property routing, identifier resolution, points ↔ $, eligibility, allocation, business date → gaming day, display text rendering from per-property template and placeholder registry (D-11); balances only for swipe or keyed lookup (D-20) |
| Per-property configuration | Routing, outlet → CompLocId, tender kinds, eligibility, transaction types, policy flags, balance display template (D-11) |
| Error-mapping catalogue | nConnect / gateway conditions → Toast error codes + staff messages, incl. PIN-protected account (D-19); separate loyalty and tender tables (D-22) |
| Nightly reconciliation | Worker Service, per property after closeout; Toast vs ledger vs OASIS; classes M, E1–E7; safe auto-credits; reports |
| Admin API and page | Role-based access for ECL users; configuration screens; reconciliation review queue; change audit |
| Observability | Serilog (files + Event Log), OpenTelemetry, IIS logs, health checks, PII redaction, latency dashboards (500 ms / 5 s), alerts |
| Hosting | Windows Server + IIS in DMZ, one server per environment (DEV, SANDBOX-QA, PROD); app pool AlwaysRunning + Preload; workers as Windows Service |
| Network | Reverse proxy / WAF, TLS 1.2+, public CA cert, inbound allow-list of Toast IPs (4 sandbox, 9 production), internal rule to nConnect and IdentityServer; no VPN |
| Secrets | DPAPI-protected on the server, readable only by app pool and Windows Service identities (D-35, `docs/secrets-runbook.md`) |
| CI/CD | GitHub Actions; self-hosted runner on DMZ jump box; WinRM over HTTPS; environment approvals; EF migration bundle; health check; folder-switch rollback |
| DR | VM backups / snapshots, rebuild procedure; PostgreSQL WAL archiving with PITR (RPO ≤ 5 min, RTO ≤ 1 h) |
| Test tooling & certification | Postman Toast simulator, WireMock nConnect simulator, contract, certification, sandbox, load and security tests |
| Operations runbook | Deployment, patching, recycling, monitoring, key rotation, nConnect outage, Toast offline mode, reconciliation exceptions |
| Inbound middleware | Static API key per environment as a bare `Authorization` value (old + new accepted during rotation; invalid → `ERROR_INVALID_TOKEN`) behind a pluggable authenticator interface (D-34), restaurant allow-list, correlation ID, request validation; never answers 3xx (D-31) |

## 7. Out of scope
- Credit cards (Toast + ECL card provider), Toast gift cards, cash handling
- Toast discounts and paper-coupon validation (Toast-native, configured by ECL)
- OASIS offers / coupons (not used by ECL; mobile-app offers already arrive as comp balance)
- LOYALTY_SIGNUP (enrollment happens at the Players Club)
- Refund or void of a **single item** paid with a player tender – whole payment or whole check only
- Exclusion handling (DAP / Self / Casino) for F&B (D-09)
- PIN entry (D-08)
- Open tabs for player benefits
- Orders API checks, Online Ordering checks and contactless payments (Tender API not usable there)
- Kiosk / guest-facing display flows (staff-facing only; safe fallback per D-20)
- Processing while the Toast location is offline (Toast does not send loyalty or tender calls offline)

## 8. Non-functional requirements
| NFR | Target |
|---|---|
| Latency | Average ≤ 500 ms, max 5 s (Toast). Internal targets: p50 ≤ 300 ms, p99 ≤ 2.5 s, hard cut-off 4.5 s |
| Availability | 99.9 % during outlet operating hours |
| Data integrity | Zero duplicate postings; 100 % of postings reconciled daily |
| Configurability | Eligibility, limits and lookup rules per property without code changes |
| Security | TLS 1.2+, DPAPI secrets, no PII / card data in logs, least-privilege nConnect permissions |
| Recoverability | RPO ≤ 5 min, RTO ≤ 1 h |
| Certification | Pass the applicable Toast loyalty and tender test cases |
| Webhooks | 2xx within 2 s |

## 9. Key assumptions
- Toast check is the source of truth for what was sold; OASIS is the source of truth for balances.
- ECL maintains comp / points eligibility tags in Toast menus (Charline Padgett).
- ECL, Toast and Aristocrat provide sandbox / test environments, credentials, test cards and network access on time.
- No partial approval of a requested amount is documented by Toast; D-24 (reject, never cap) applies until O-18 is answered.

## 10. Decisions
| ID | Area | Decision | Basis |
|---|---|---|---|
| D-01 | Toast access | The custom integration gets access to the Toast Tender and Loyalty APIs. | Confirmed by Toast |
| D-02 | Player lookup | Card swipe (`swipeData`) supported in TENDER_SEARCH; LOYALTY_INQUIRE takes swipe, scan or keyed account number. LOYALTY_SEARCH only searches by name, email or phone. | Toast; Toast docs |
| D-03 | Player lookup | Loyalty and tender flows share the player identification; staff do not identify the player twice. | Toast |
| D-04 | OASIS posting | Debits and credits use `POST PlayerInfo/{playerId}/Transactions?isidempotent=true`. Redemption has no external ID and is not duplicate-safe. | nConnect pp. 119-120, 164-167 |
| D-05 | Idempotency | Toast duplicates: Toast-Transaction-GUID + Type + tenderIdentifier. nConnect duplicates: PlayerID + account + ExternalTransactionId (≤ 20 chars); 201 new, 200 duplicate. After a timeout, look up by ExternalTransactionId. | Toast tender spec; nConnect pp. 105, 119-120, 172 |
| D-06 | Daily limit | Configured in OASIS ($500 The Nash, $300 Kentucky); nConnect answers "patron is over limit"; gateway maps it to ERROR_UNABLE_TO_PROCESS_REASON with a staff message. | ECL / Aristocrat; Toast tender spec |
| D-07 | nConnect token | Design for ~60 s lifetime and no refresh token: keep in memory, renew in background. | nConnect p. 17 |
| D-08 | PIN | No PIN; card swipe is the control at The Nash. PIN-protected players are rejected (D-19). | ECL |
| D-09 | Exclusions | DAP / Self / Casino exclusion handling out of scope. Barred (PlayerStop), inactive players, lost or expired cards and frozen accounts still rejected. | ECL |
| D-10 | Audit user | Dedicated OASIS service account (e.g., TOAST_GATEWAY); Comment carries Toast check number and outlet; employee recorded from Orders API after close. | ECL; Toast tender spec |
| D-11 | Balance display | LOYALTY_INQUIRE: `pointsBalance` + text summary built from a per-property template with placeholders, e.g. `Comp {Comp} · Points {Points} (≈ {PointsAsDollars})` → "Comp $45.00 · Points 12,500 (≈ $12.50)". Placeholders come from the balance kinds returned by the player-system adapter (system-neutral names, D-18); adding a balance to the display (e.g. `{Promo}`) is a template change only. Unknown placeholders rejected on save; max length enforced. Display-only placeholders never count toward TENDER_SEARCH "Available". Promo is not shown in Phase 1; `{Promo}` is available for future use. | Product; 23 Nov 2026 |
| D-12 | Tips | Comps: gratuity prompt off on "Player Comps"; TENDER_GRATUITY rejected. Points: rejected by default, per-property flag to allow. Any `tipAmount` on TENDER_REDEEM is ignored; tips are handled only through TENDER_GRATUITY. | Product; Toast tender guide (TENDER_GRATUITY "to consume all tips"), reviewed 20 Nov 2026 |
| D-13 | Eligibility | Menus V2 item tags ("Comp eligible", "Points eligible"), menu group fallback, no sales categories; matched against synced menu data. | Product; Toast tender spec, Menus V2 |
| D-14 | Tender model | Points and comps are Toast tenders (alternate payment types), never discounts. | Scope calls 15 Oct 2026 |
| D-15 | Refund granularity | Whole payment or whole check only; single-item refunds not implemented. | Toast Developer Support response (Oct 2026) |
| D-16 | Hosting | On-prem Windows Server + IIS in the DMZ, PostgreSQL, no cache tool, single IIS server per environment; code on GitHub; access via jump box. | Nov 2026 hosting decision |
| D-18 | Architecture | Player-system abstraction: Ports & Adapters. Application defines system-neutral ports (lookup, balances, idempotent value posting, domain error codes); nConnect is the first adapter (anti-corruption layer, internal facade over multi-call flows). The player system is chosen per property by config key (keyed DI). No generic connector, runtime plugins or bus on the hot path. | Nov 2026 architecture analysis; details in `D-18-player-system-abstraction.md` |
| D-19 | PIN-protected players | If `PinProtected = true` on the player profile, the card used, or the account being charged, the gateway rejects the player tender with the staff message "PIN-protected account – please see the Players Club". It checks at lookup (TENDER_SEARCH / LOYALTY_INQUIRE) and again before posting (TENDER_REDEEM). No PIN is requested (D-08). Each rejection is logged and recorded in the ledger with reason `PIN_PROTECTED`; nothing is posted to OASIS. Applies to swipe and keyed lookup. | Plana proposal 23 Nov 2026 – **pending ECL approval (Charline Padgett)**; nConnect PlayerProfile / PlayerCard / PlayerAccounts `PinProtected` |
| D-20 | Kiosk / guest-facing safety | The design stays staff-facing (no kiosk or GFD flows), with a safe fallback in case such devices send requests: LOYALTY_SIGNUP is always declined with a clean error (ERROR_ACCOUNT_INVALID), and balance details are returned only when the player was identified by card swipe or keyed account number. Lookups by phone, email or name return no balances. | Plana decision 23 Nov 2026; Toast kiosk / GFD loyalty workflows (doc.toasttab.com); SIGNUP response confirmed by Toast Developer Support, 24 Nov 2026 |
| D-21 | Spec traceability | Every Toast / nConnect header, field, enum, status code, timing and behavior used in code has a row in `docs/spec-traceability.md` with its official source (doc.toasttab.com URL + section, nConnect PDF page, or the pinned nConnect sandbox Swagger definition, `spec-traceability.md` §4; PDF/Swagger conflicts become open items). No source → open item, no code. | Implementation plan review, 23 Nov 2026 |
| D-22 | Error codes | Two error catalogues: loyalty and tender, each using only the codes its API documents. Loyalty has no `ERROR_UNABLE_TO_PROCESS*` or `ERROR_INSUFFICIENT_FUNDS`. Invalid API key → `ERROR_INVALID_TOKEN`; invalid payload → `ERROR_INVALID_INPUT_PROPERTIES`; unknown or unsupported type (incl. LOYALTY_TRANSFER) → HTTP 400 + `ERROR_INVALID_TOAST_TRANSACTION_TYPE`, each occurrence logged. HTTP 200 = ACCEPT, 400 = error status, 500 = unexpected. Loyalty responses never rely on staff-visible text; `message` is filled for logs only (O-24). Staff text goes only in tender `errorDetails.errorMessage` (with `ERROR_UNABLE_TO_PROCESS_REASON`). | Toast loyalty error handling; loyalty how-to guide; Tender `TenderTransactionStatus` (doc.toasttab.com, 20 Nov 2026); Toast Developer Support confirmation, 24 Nov 2026 |
| D-23 | Replay | Every loyalty and tender transaction type is replay-safe and returns the stored response for a duplicate. The gateway does not rely on any Toast retry count or interval (Toast only says it "may close the socket and send another request" after 5 s). | Toast latency and idempotence docs |
| D-24 | Payment amount | Toast does not document returning less than the requested amount. Until O-18 confirms it, TENDER_RETRIEVE_PAYMENTS never caps: if the request exceeds the eligible amount, balance or limit, it is rejected (`ERROR_INSUFFICIENT_FUNDS` or `ERROR_UNABLE_TO_PROCESS_REASON`) with the available amount in the staff message. | Toast tender spec |
| D-25 | Reconciliation key | `Payment.tenderTransactionGuid` (Orders API) is not used: Toast marks it "For internal use only". The ledger ↔ Toast payment match key is set by O-26. | Toast Orders API `Payment` schema |
| D-26 | Phase 1 sync | Phase 1 syncs Restaurants (timeZone, closeoutHour), Configuration (revenue centers, alternate payment types) and Menus V2 (items, groups, itemTags). Labor API and Configuration `/discounts` are not synced. | No consumer (employee comes from Orders, D-10) |
| D-27 | Crash recovery | A sweeper resolves PENDING ledger entries through the posting lookup by external ID, at startup and periodically, not only in nightly reconciliation. | Implementation plan review |
| D-28 | Concurrency | Tender transactions on the same check are serialized (lock per check GUID), so the eligible amount is never allocated twice by parallel devices. | Implementation plan review |
| D-29 | Lost Toast response | If OASIS was debited but Toast timed out and removed the payment, the webhook / Orders polling safety net detects it intraday and reconciliation class E1 auto-credits. | Toast latency docs; UC-04 |
| D-30 | Opaque tokens | tenderIdentifier and loyalty identifiers are opaque tokens built with a versioned key ring; after rotation the previous key stays valid for one business day. Never built from sensitive data. | Toast tender spec ("should never be generated using a guest's sensitive information") |
| D-31 | Network | Toast paths never return 3xx (no HTTP→HTTPS or trailing-slash redirect at IIS, proxy or WAF). HTTPS with TLS 1.2+. | Toast endpoint requirements |
| D-32 | Loyalty fields | `AccountInfo.pointsBalance` is a formatted string. `redemptionLimit.maxRedemptions = 0` (no offers); null would mean unlimited. | Toast Loyalty `AccountInfo` / redemption limit schema |
| D-33 | Points ↔ dollars conversion | Rate read from OASIS (`PropertyInfo/Setting`, PointsPerDollar); expected 100 points = $1. OASIS points are whole numbers, so at 100:1 one point = one cent and no rounding is needed for debits or display. The gateway accepts only a rate that is a multiple of 100; any other value keeps the last good rate and raises an alert. Staff never see a dollar value higher than the player can spend. | ECL email (Preston Collins), 23 Nov 2026; working session with Sam, 23 Nov 2026 (Agilysys reads PointsPerDollar from nConnect) |
| D-34 | Inbound authentication | Static API key in the `Authorization` header, confirmed by Toast Developer Support (JWT deprecated). Plana generates one key per environment and provides it to the Toast integrations team during setup; rotation by agreement with Toast (old + new accepted during the switch). Authentication sits behind a single interface in the inbound middleware (e.g. `IInboundAuthenticator`); a JWT implementation could be added behind it without changing handlers, but is not planned. | Toast developer guide: apiLoyaltyIntegrationAuthentication.html, apiAuthenticatingRequestsFromToastApiClients.html; Toast Developer Support confirmation, 24 Nov 2026 |
| D-35 | Secrets and endpoint configuration | Non-secret settings (hosts, endpoint paths, timeouts, secrets-file path) go in committed `appsettings.{Environment}.json` (`Development`, `SandboxQa`, `Production`); business rules stay in per-property PostgreSQL configuration. Credentials (nConnect, Toast, inbound API key, webhook secrets, DB password) are kept in `dotnet user-secrets` on DEV (shared id `plana-toast-gateway`, simulator/sandbox values only). On servers they are kept in one JSON file encrypted with machine-scope DPAPI plus app entropy (`D:\PlanaGateway\config\secrets.dpapi`, outside the deploy folder), in a folder readable only by the app pool and Workers service identities. The file is read at startup and loaded last, so it overrides other sources, and the app fails fast if the file is missing or cannot be read. It is provisioned and rotated on the server by an admin (`deploy/Set-GatewaySecret.ps1`, `deploy/Set-SecretsAcl.ps1`); secrets are never sent through GitHub Actions. TLS private keys live in the `LocalMachine\My` store as non-exportable keys and are referenced by thumbprint. Cloud vaults were rejected (no DMZ egress; credentials stay on property). | `docs/secrets-runbook.md`; CLAUDE.md security rules |
| D-36 | Negative balance guard | OASIS allows negative Points and Comps balances (`AllowNegative: true`, V-5), so the gateway never relies on OASIS to reject an overspend. It prevents a negative balance itself: (1) TENDER_RETRIEVE_PAYMENTS rejects any amount above the available balance (D-24); (2) TENDER_REDEEM reads the balance again from OASIS **immediately before posting**, inside the per-check lock (D-28), never from a cache or the earlier lookup, and rejects with `ERROR_INSUFFICIENT_FUNDS` and the available amount if the debit would take the balance below zero; nothing is posted. Which balance field is used (`AccountBalance` or `AccountAvailability`) is fixed once a player-level response is captured (O-34). Residual risk: a spend at another outlet or the cage between that read and the post can still overdraw. If the balance returned after the posting is negative, the gateway logs it, raises an alert and flags the ledger entry for the reconciliation review queue; it does not reverse the debit automatically. The extra nConnect read counts toward the time budget (O-08). | Plana decision 3 Dec 2026 (closes O-40); nConnect sandbox call V-5 |
| D-37 | nConnect boolean fields sent only when true | Every non-required boolean in nConnect responses (the sandbox Swagger marks no field as required, so this is every boolean) is included only when `true`; an absent field and an explicit `false` are both read as `false`. Examples: `PinProtected` (profile, card, account), `IdLost`, `IdActive`, `PlayerActive`, `PlayerPrivacy`, `AccountFrozen`, `PlayerVIP`. Consequence for safety checks that block on `false` (e.g. `PlayerActive`, `IdActive`): an absent value blocks. | Plana, 3 Dec 2026 (answer to O-41); consistent with sandbox calls V-6…V-8 |

## 11. Open items
| ID | Owner | Question / request | Why it matters | Affects |
|---|---|---|---|---|
| O-01 | Aristocrat / ECL IT + Finance | Asked 23 Nov 2026, awaiting reply. The current POS endpoint list has no write call. Confirm how the InfoGenesis/Agilysys adapter debits comps and points (Transactions, the Redemption issue → settle/void flow, or another interface), and whether OASIS comp reports include postings made through PlayerInfo/{id}/Transactions. D-04 still holds (nConnect pp. 119–122, 125). **Swagger 2 Dec 2026 (spec-traceability §4):** the Redemption issue → settle/void flow exists (`POST /api/v1/PlayerInfo/{playerId}/Redemption`, model with Issue/Settle/Void fields and Status). The business question is unchanged. | Comp reports, reconciliation (O-19) | UC-02/03/04 |
| O-02 | Aristocrat | Can the remaining daily limit be read before posting (AccountLimitBalance / RunningTotal)? Endpoint? Limits by rank (RankLimits)? PDF pass 24 Nov 2026: AccountLimitBalance dataset exists (p. 131) but no endpoint returns it (N-10). **Swagger 2 Dec 2026 (spec-traceability §4):** `GET …/PlayerInfo/{playerId}/Accounts` returns `PlayerBalance.AccountLimitBalances` {LimitId, RunningTotal, ExpiresOn}, and `GET /api/v1/propertyinfo/ClubRanks` returns `RankLimits` {RankLimitId, AccountType, TransactionType, Amount, IsDailyLimit}. **Still open:** is LimitId = RankLimitId, is remaining = Amount − RunningTotal, and does RunningTotal reset at gaming day? | Pre-check, show remaining | UC-03 |
| O-03 | Aristocrat | Real `expires_in` of the nConnect token (PDF sample p. 17: 59 s) **Sandbox calls 2 Dec 2026 (spec-traceability §5):** token call works; `expires_in` not captured yet. | Renewal timing (D-07) | All |
| O-04 | Aristocrat | Sample error bodies: 404, over limit, insufficient balance, frozen account, 301 merge (PDF p. 18 lists only generic 201/400/404/500; no error body or 301 format, N-14/N-15) **Swagger 2 Dec 2026 (spec-traceability §4):** no 301, no error model, only 200/204 documented; `PlayerInfo` carries `ErrorCode` / `ErrorText` strings. Unchanged. | Error-mapping catalogue | All |
| O-05 | Aristocrat / ECL IT | Test OASIS per property with test players and cards | Sandbox and certification | All |
| O-06 | — | **Retired 23 Nov 2026.** Not used; stray reference removed from UC-01. | Explains the numbering gap | — |
| O-07 | ECL | ~~Handling of `PinProtected` accounts~~ **Closed 23 Nov 2026 by D-19.** | — | UC-01 |
| O-08 | Engineering | Time budget per request vs 5 s limit with retries and several nConnect calls | Latency NFR | All |
| O-09 | Toast / ECL | Request the Orders webhook subscription from Toast support | Safety net, reconciliation | UC-04 |
| O-10 | ECL Finance | Do comps and points pay tax? | Eligible amount | UC-02/03 |
| O-11 | ECL | ~~Show promo dollars at lookup?~~ **Closed 23 Nov 2026 by D-11.** Promo not shown in Phase 1; can be added later by putting `{Promo}` in the property template (no code change). | — | UC-01 |
| O-12 | ECL | Phase 1 properties; when does Kentucky join? | Config, testing | Scope |
| O-13 | Aristocrat | TransactionType codes and Amount sign for points debit, comp debit and refund credit; CompLocId per revenue center (PDF: `CompLocId` is not a Transactions field, only `LocationId`; N-12) **Swagger 2 Dec 2026 (spec-traceability §4):** type lists are readable at `GET /api/v1/propertyinfo/TransactionType` and `GET /api/v1/propertyinfo/Accounts` (TransactionType is a string; `TransactionEffect` enum 0–3 has no documented meaning). `CompLocId` is on `PlayerBalance`, not `Transaction`. **Still open:** which codes to use, Amount sign, meaning of TransactionEffect. **Sandbox call V-5, 3 Dec 2026:** `propertyinfo/Accounts` did not return the `Transactions` list from the Swagger model, so the codes must come from `GET /api/v1/propertyinfo/TransactionType` (not yet called). | Posting payloads | UC-02/03/04 |
| O-14 | ECL | ~~Any kiosk / guest-facing display use?~~ **Closed 23 Nov 2026 by D-20.** | — | UC-01 |
| O-15 | Toast / Aristocrat | Sam (23 Nov, working session): the raw encoded swipe data is sent as-is to nConnect, which returns the player card number (based on another system; track 1 vs 2 unknown). Still to confirm: Tiffany – exact CardSwipe format; Toast – what the POS sends on a swipe. **Swagger 2 Dec 2026 (spec-traceability §4):** `CardSwipe` / `IdPrintedOnCard` do not appear in Swagger at all (see O-38). `PlayerCard` has IdNumber, IdEncoding, IdReaderType, Track1–3. Unchanged. **Sandbox calls 2 Dec 2026 (spec-traceability §5):** CardSwipe search not yet exercised (the exported "CardSwipe" request searched IdPrintedOnCard). **Sandbox call V-6, 3 Dec 2026:** `$search=CardSwipe=<value>` works when the value is the 18-digit card number as plain digits. **Sandbox call V-8, 3 Dec 2026:** the value that matched is the card's stored `Track1` (`PlayerInfo/{playerId}/Card`), so `CardSwipe` matches on track 1 content. **Still open:** what Toast sends in `swipeData` (raw track data with sentinels, or digits only) and whether the gateway must extract the number first. | Player search | UC-01 |
| O-16 | ECL / Aristocrat | ~~Rounding rule for points ↔ dollars (PointsPerDollar)~~ **Closed 23 Nov 2026 by D-33.** | — | UC-01/02 |
| O-17 | ECL | Alcohol eligibility rules per jurisdiction (NH, KY) | Eligibility engine | UC-02/03 |
| O-18 | Toast | Confirm TENDER_RETRIEVE_PAYMENTS can return an amount lower than requested (cap by eligible / balance / limit) | Partial payment flow | UC-02/03 |
| O-19 | ECL Finance | Reconciliation: E2 handling, auto-credit limits, report format, recipients and timing | Reconciliation | UC-04 |
| O-20 | ECL IT | Monitoring platform available on-prem for OpenTelemetry | Observability | Ops |
| O-21 | ECL | Which other player / casino-management systems besides OASIS nConnect are expected (vendor, property, timing)? | Validate the player-system ports (D-18) against a real second API early | Architecture |
| O-23 | Toast | ~~How should a partner that does not support transfers answer LOYALTY_TRANSFER?~~ **Closed 24 Nov 2026 by D-22** (HTTP 400 + `ERROR_INVALID_TOAST_TRANSACTION_TYPE`, confirmed by Toast Developer Support and the error handling page). | — | UC-01 |
| O-24 | Toast | ~~Which loyalty errors / messages does the POS show to staff?~~ **Closed 24 Nov 2026 by D-22.** None: loyalty `message` is logging only (Toast Developer Support; error handling page note). The same page's `ERROR` description contradicts this; verify in sandbox (certification test). | — | UC-01 |
| O-25 | Toast | Allowed values of `tenderPayments[].type` for a custom alternate payment type (no enum published; STORED_VALUE appears only in a PMS example) | TENDER_RETRIEVE_PAYMENTS response | UC-02/03 |
| O-26 | Toast | Documented key linking a tender payment to the Orders API `Payment` (e.g., is the `paymentGuid` in `tenderPayments` equal to Orders `Payment.guid`?). `tenderTransactionGuid` is internal-only (D-25). | Reconciliation and refund safety net | UC-04 |
| O-27 | Toast | Webhook signature is HMAC-SHA256 over body + timestamp, but no timestamp header is documented. Which timestamp, and where is it sent? | Webhook signature verification | UC-04 |
| O-28 | Toast | ~~Inbound authentication method for Toast → gateway requests~~ **Closed 24 Nov 2026 by D-34.** Static API key confirmed by Toast Developer Support (JWT deprecated); key defined by Plana and provided to the Toast integrations team during setup. | — | UC-01 |
| O-29 | Aristocrat | nConnect rate and concurrency limits; is there a query listing a day's postings by the gateway service user (orphan scan)? PDF: none documented; transactions listable only per player + account (N-16). | Resilience settings; reconciliation E5 | All, UC-04 |
| O-30 | ECL | Retention period for ledger, webhook inbox, orders data and logs (gaming / financial regulation) | DB design, purge jobs, DR, privacy | Ops |
| O-31 | ECL IT / Plana | Admin page identity source (AD, Entra ID, other) and UI technology | Admin API and page | Admin |
| O-32 | ECL | Check items not found in synced menu data (e.g., added today): reject, or apply the property default eligibility? | Eligibility engine | UC-02/03 |
| O-33 | Toast | D-22 / O-24 say the loyalty `message` is filled for logs only, but the pinned Loyalty 1.1.0 schema has no `message` on `LoyaltyTransactionResponse` (only `RejectedRedemption.message`). Where does `message` go, or should the gateway omit it? Until answered the DTO does not include it. | Loyalty error responses | UC-01 |
| O-34 | Aristocrat | nConnect JSON is not shown in the PDF: response shapes of player search, `PlayerInfo/{id}` (+ `$select=accounts`), accounts, transaction POST, ExternalTransactions lookup (and its 404 meaning); JSON spelling of fields printed with spaces (`Preferred Name`, `Rank Name`, `Reference Transaction Id`). Need sample responses from the test env or a schema. **Swagger 2 Dec 2026 (spec-traceability §4):** **Mostly answered.** Models give field names and types for PlayerInfo, PlayerProfile (`PreferredName`, `RankName`, `LastName1`/`LastName2`), PlayerAccountBalance, PlayerBalance, Transaction (`ReferenceTransactionId`), PlayerStop, PropertySetting. **Still open:** body of the transaction POST (`System.Object`), ExternalTransactions lookup when nothing matches, and one real sample to confirm property casing on the wire. **Sandbox call V-5, 3 Dec 2026:** `propertyinfo/Accounts` returns PascalCase names exactly as in Swagger, and fields with no value are left out (not sent as null), so DTO fields must be optional. Casing is confirmed for one endpoint only; player-level responses not yet captured. **Sandbox call V-6, 3 Dec 2026:** player search returns a `PageResult` with `Items` only (`NextPageLink` / `Count` absent), while V-5 is a plain array, so the wrapper depends on the endpoint. Items hold `PlayerID` (string) and a partial `PlayerProfile` only: no accounts, cards or stops (`$select=accounts` not tried). Missing values are both omitted and sent as `null` (`ExternalSystemId`), so DTO fields must be optional and nullable. Date-times have no offset. | nConnect DTOs (P0.C.2, P1.3) | UC-01–04 |
| O-35 | Aristocrat | nConnect connection data per environment: API host + version (`api/vX/`), token (Authorization) endpoint path, scope / Realm value. **Partly answered 1 Dec 2026 (Plana-provided sandbox endpoint list), used for DEV and SANDBOX-QA:** API base `https://3p-wallet-svc3.dev.local:50143/ATI.nConnectOasis/api/v1/`, token `…/ATI.IdentityServer/issue/oauth2/token`, sandbox client and service user issued (in user-secrets / DPAPI file, D-35). **Still open:** Realm value; PROD host. **Swagger 2 Dec 2026 (spec-traceability §4):** base URL and version v1 confirmed by the Swagger host/basePath. Token endpoint not in Swagger. Still open: Realm, PROD host. **Sandbox calls 2 Dec 2026 (spec-traceability §5):** token flow works at the configured token endpoint; **sandbox Realm/scope = `urn:nC_realm`**. Still open: PROD host and PROD Realm. | Client options | All |
| O-36 | Aristocrat | ~~`AccountType` codes for the Point and Comp accounts~~ **Closed 3 Dec 2026 by sandbox call V-5** (`GET /api/v1/propertyinfo/Accounts`, spec-traceability §5): **Points = `"1"`, Comps = `"2"`** (Promo = `"4"` for a future `{Promo}`, D-11). `AccountType` is a JSON string on the wire, as in Swagger. The codes go in per-property configuration, not code, and the startup check (P1.3.13) matches them by `AccountName` against `propertyinfo/Accounts` in each environment, so a different PROD value is caught before any tender. | — | UC-01–03 |
| O-37 | Aristocrat | Which `PropertyInfo/Setting` entry holds PointsPerDollar (`SettingName` value) and is the path `Setting` (p. 31) or `Settings` (p. 22)? **Swagger 2 Dec 2026 (spec-traceability §4):** path answered: `GET /api/v1/propertyinfo/Setting` or `…/Setting/{settingName}` (lowercase; `Settings` does not exist). **Still open:** the SettingName that holds PointsPerDollar, and where EndOfDay comes from (`PropertyProfile` has TimeZone but no EndOfDay; `propertyinfo/Shift` and `AreaShift` exist). | Rules engine (D-33) | UC-01/02 |
| O-38 | Aristocrat | Player search syntax: the PDF documents `PlayerInfo?$search=<Property>=<value>` (CardSwipe, IdPrintedOnCard, names, phone, email), but the sandbox Swagger shows OData v3 `ODataQueryOptions` with no `$search` and no CardSwipe / IdPrintedOnCard field. Which query does this nConnect version accept for card swipe, printed card number and name/phone search (`$search`, `$filter`, other)? **Sandbox calls 2 Dec 2026 (spec-traceability §5):** `$search=IdPrintedOnCard=<value>` works on the sandbox, so the PDF syntax is accepted at least for that field. **Sandbox call V-6, 3 Dec 2026:** `$search=CardSwipe=<value>` also works. **Still open:** name / phone / email searches. | Player lookup cannot be coded on a conflicting source | UC-01 |
| O-39 | Aristocrat | Idempotent posting: the PDF documents `…/Transactions?isidempotent=true` (201 new / 200 duplicate, key PlayerID + account + ExternalTransactionId), but the sandbox Swagger has no `isidempotent` parameter and lists only `200 System.Object`. Is it supported in this version, what does each case return, and what does a duplicate return? | Safe retry and replay of debits/credits (D-05) | UC-02/03/04 |
| O-40 | Aristocrat / ECL | ~~Does OASIS accept a debit larger than the balance (`AllowNegative: true` on Points and Comps, V-5)?~~ **Closed 3 Dec 2026 by D-36.** The gateway prevents negative balances itself, whatever OASIS allows. | — | UC-02/03 |
| O-41 | Aristocrat | ~~Search and `PlayerInfo/{playerId}` (V-6, V-7) leave out `PinProtected`, `PlayerPrivacy`, `PlayerVIP` and cards: does an absent boolean mean `false`, where does card data come from, does a lost card still match `CardSwipe`?~~ **Closed 3 Dec 2026 by D-37** (absent boolean = `false`, for every boolean). Card data comes from `PlayerInfo/{playerId}/Card` (V-8). Whether a lost card still matches the search no longer matters: the `IdLost` check rejects it either way. | — | UC-01 |

## 12. Stakeholders
| Role | Who |
|---|---|
| Final scope approver (ECL) | Charline Padgett |
| Client contact (ECL) | Sam McKenna |
| Toast integrations | Kyle Kapanek, Charles Blase |
| Aristocrat nConnect | Tiffany Summers |
| Solutions Architect (Plana) | Alejo |
| Project Manager (Plana) | Daniel Luddy |

## 13. Sources
- Toast developer guide and OpenAPI specs (doc.toasttab.com, checked 2026-11-17; re-checked 2026-11-20 for the implementation-plan review)
- `docs/implementation-plan.md` (review findings §A–§D); `docs/spec-traceability.md` (D-21)
- Aristocrat nConnect API v1.8.4021 (internal; do not commit)
- nConnect sandbox Swagger definition (ATI.Oasis.Web.API v1), exported 2 Dec 2026: `docs/nconnect/` (SHA-256 in `spec-traceability.md` §4)
- Toast POS – Aristocrat OASIS Integration Summary v0.7 (16 Oct 2026)
- Scope definition calls, 15 Oct 2026; Toast Developer Support response, 21 Oct 2026
