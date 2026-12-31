# Implementation plan – Toast ↔ OASIS Integration Gateway (rev. 2)

## Context
The repo has docs (`CLAUDE.md`, `docs/scope.md`, `docs/D-18-…md`, `docs/spec-traceability.md`,
`docs/use-cases/UC-01..04`) and the `skills/` folder. There is no code yet. This plan breaks Phase 0 + Phase 1
(~10 weeks) into small tasks (½–2 days each), grouped by phase, and outlines Phase 2 (Kentucky property).

Ground rule: **nothing in a Toast or nConnect request or response may come from assumption.** Every header,
field, enum, status code, timing and behavior must trace to an official source: doc.toasttab.com, or the
nConnect API v1.8.4021 page number. Anything without a source becomes an open item and is not built. A check of
doc.toasttab.com (20 Nov 2026) found several conflicts between our own docs and Toast's (section B below).

**Status 23 Nov 2026:** all actions in §B and §D were accepted and applied to `scope.md` and UC-01…UC-04
(task P0.S.4 ✅). They are recorded as decisions **D-21…D-32** and open items **O-23…O-32**; O-06 is retired.
**23 Nov 2026:** UC-05, UC-06 and UC-07 (not required / on hold) were removed from scope with their decisions,
open items and plan tasks (D-17, O-22, reconciliation class E8, Phase 3).
See the "Resolved by" lists under §B and §D.

> **16 Dec 2026 – Loyalty-only (D-38 accepted, O-48 closed).** Toast confirmed that the Tender API does not support card
> swipe (D-02), so points and comps go through the Loyalty API. Tender-only tasks are marked **Dropped (D-38)** and the
> others are reworded; IDs are kept. The sequence and estimates below have **not** been recalculated yet. Sections A–E
> are the November review record and still describe the tender design.

### Conventions
- ID `P<phase>.<group>.<n>` · ⛔ = blocked by an open item · 🔒 = "Ask before" approval (NuGet, DB schema,
  Toast-facing contract, deploy/IIS/workflows) · 📄 = needs a traceability-matrix row before coding
- DoD per CLAUDE.md: build with `-warnaserror`, tests cover happy path, every alternate flow, nConnect timeout and idempotent replay, UC acceptance criteria ticked.

---

## Ground rule: spec traceability (new)
1. **Spec baseline:** pin the Toast OpenAPI specs used (Loyalty 1.1.0, Tender 0.1.0, Orders v2, Menus V2,
   Restaurants, Configuration, Authentication, webhooks) with retrieval date. Committing them needs 🔒 and a Toast
   licensing check; otherwise store URL + date + hash. The nConnect PDF stays **out of git**: cite page numbers only.
2. **Traceability matrix** `docs/spec-traceability.md`: one row per header / field / enum / status code / timing /
   behavior used in code, with columns: item · direction · source (URL+section or nConnect page) · verified by/date · used in (class).
3. **Gate:** a DTO, mapper, error mapping or handler task may start only when every item it uses has a verified row.
   Items with no source go to scope.md as O-xx. Code must not "guess" them.
4. Contract tests (P1.14.2) check DTOs against the pinned OpenAPI files.

---

## Review findings

### A. Toast facts verified on doc.toasttab.com (usable, add to the matrix)
| Topic | Documented fact |
|---|---|
| APIs | Loyalty Integration API 1.1.0 and Tender Integration API 0.1.0. Toast calls a partner-hosted endpoint. |
| Auth | Static API key, **bare value** in `Authorization` (no "Bearer"), ≤ 255 chars, separate sandbox/prod keys, rotation coordinated with Toast. IP allow-listing does not count as authentication. Invalid key returns `ERROR_INVALID_TOKEN`. |
| Headers | Loyalty: `Authorization`, `Toast-Restaurant-External-ID`, `Toast-Transaction-GUID`, `Toast-Transaction-Type`. Tender: the same four plus `Toast-Alternate-Payment-Type-GUID`. |
| Tender types | SEARCH_CONFIG, SEARCH, RETRIEVE_DISCOUNTS, RETRIEVE_PAYMENTS, REDEEM, GRATUITY, REVERSE |
| HTTP | 200 for ACCEPT, 400 for an error status, 500 for an unexpected failure |
| Latency | 500 ms average, 5 s maximum, after which Toast "may close the socket and send another request". The partner returns the cached response for duplicates. |
| Loyalty retries | REVERSE is retried with the same GUID, ACCRUE with a new GUID, REDEEM is not retried |
| Search | `searchTermNames[]` {key, value, tenderPropertyType, maxLength}. `searchTransactionInformation` holds swipeData, scanData, searchTerms[], orderGuid, checkGuid, revenueCenterGuid. Results hold tenderIdentifier, properties, additionalProperties, expansionSearchCriteria, tenderCoupons. tenderIdentifier must not be built from sensitive data. |
| Payments | `tenderPayments[]` {name, identifier, type, amount, tipAmount, paymentGuid} |
| Reverse | `reverseTransactionInformation` holds transactionToUpdate, paymentsToRemove, tenderPaymentsToRemove, discountsToRemove, tenderDiscountsToRemove, tenderCouponsToRemove, checkInfo, originalTransactionStatus, orderGuid. Only REDEEM and GRATUITY can be reversed. |
| Staff message | Tender `ERROR_UNABLE_TO_PROCESS_REASON` + `errorDetails.errorMessage` |
| Webhooks | HMAC-SHA256 over body + timestamp with a per-subscription secret (Base64 in the sample). 2xx within 2 s. Retried on timeout/404/429/5xx after 5 min and 10 min, then never. Headers Toast-Attempt-Number, Toast-Event-Type, Toast-Event-Category, Toast-Restaurant-External-ID. Dedupe on event `guid`. Events `order_updated`, `channel_order_updated`. |
| Orders API | ordersBulk `businessDate=yyyymmdd`, pageSize ≤ 100. Rate limits 5 req/s per client per location, 20 req/s global, 10,000 per 15 min. `refundStatus` NONE/PARTIAL/FULL. `refund` {refundAmount, tipRefundAmount, refundDate, refundBusinessDate, refundTransaction} |
| Ref data | Restaurants `general.timeZone` (IANA name), `closeoutHour` 0–12. Menus V2 `itemTags`. |
| Network | HTTPS with TLS 1.2+. Endpoint **must not return 3xx**. Toast source IPs: 9 prod, 4 sandbox (same list for webhooks). |
| Offline | Loyalty and tender calls are not sent offline (offline mode starts ~40 s after connectivity loss). Accruals are queued and sent later. The Tender API cannot pay Orders API, Online Ordering or contactless checks. |

### B. Our docs vs Toast docs: corrections needed
| # | Our doc says | Toast doc says | Action |
|---|---|---|---|
| B1 | Loyalty types list (UC-01) | Also **LOYALTY_TRANSFER** | Add handling: decline with a documented code. New open item. |
| B2 | UC-01 A4: loyalty returns `ERROR_UNABLE_TO_PROCESS` | Not in the loyalty code set. Loyalty has ACCEPT, INVALID_TOAST_TRANSACTION_TYPE, ACCOUNT_INVALID, INVALID_INPUT_PROPERTIES, TRANSACTION_DOES_NOT_EXIST, INVALID_TOKEN, TRANSACTION_CANNOT_BE_REVERSED, INVALID_RESTAURANT, ALREADY_REGISTERED, ERROR | Split the error catalogue into a **loyalty** table and a **tender** table. Fix UC-01. |
| B3 | UC-01 AC "each validation case returns its own staff message" | Loyalty custom messages are generally **not displayed** | For INQUIRE, staff messages may not show. Revise the AC and ask Toast. New open item. |
| B4 | SEARCH_CONFIG "max 4" fields | No maximum. Only the first four are shown on the lookup screen. | Fix the UC-01 wording |
| B5 | RETRIEVE_PAYMENTS returns min(requested, eligible, balance) | Partial or capped amount **not documented**. INSUFFICIENT_FUNDS means "cannot be retrieved". | Stays ⛔ **O-18**. Without confirmation, UC-02/03 must reject with the available amount in `errorMessage` and must not cap. |
| B6 | Payment `type` = STORED_VALUE | No enum is published (STORED_VALUE only appears in a PMS example) | New open item for Toast |
| B7 | UC-04 reconciliation key `payments[].tenderTransactionGuid` | The field is "**For internal use only**" | Don't use it. Match on a documented key: the `paymentGuid` we return in tenderPayments ↔ Orders `Payment.guid`, if Toast confirms. New open item. |
| B8 | Tips: points tip per flag (D-12) | Toast recommends using TENDER_GRATUITY "to consume all tips" and **ignoring a non-zero tipAmount on REDEEM** | Align D-12: ignore REDEEM tipAmount, and allow or reject only through GRATUITY. Needs approval. |
| B9 | Webhook signature "body followed by timestamp" | Which timestamp is used: **no timestamp header documented** | New open item for Toast. P1.9.3 is ⛔ until answered. |
| B10 | Loyalty auth = static key | The loyalty OpenAPI page still says JWT, while the dev guide says JWT is deprecated | Confirm static key for loyalty with Toast. New open item. |
| B11 | Toast resends after 5 s (UC-01 A5) | Only "may close the socket and send another request". No count or interval is documented, and no tender-specific policy. | Make every tender and loyalty transaction replay-safe. Don't depend on a retry count. |
| B12 | — | `pointsBalance` is a **string**. `maxRedemptions`: null = unlimited, 0 = none, absent = no restriction. | Use `0` (no offers) as UC-01 already says. Record in the matrix. |
| B13 | Labor API in Phase 1 sync | No consumer (D-10 takes the employee from Orders) | Don't sync Labor or Configuration `/discounts`. |
| B14 | scope.md | **O-06** (used in UC-01) is missing from the open-items table | Remove the reference |

**Resolved by (applied 23 Nov 2026):** B1 → O-23 · B2 → D-22 · B3 → O-24 + revised UC-01 AC · B4 → UC-01 wording ·
B5 → D-24 (O-18 still open) · B6 → O-25 · B7 → D-25 + O-26 · B8 → D-12 (edited) · B9 → O-27 · B10 → O-28 ·
B11 → D-23 · B12 → D-32 · B13 → D-26 · B14 → O-06 retired.

### C. nConnect claims not yet traced to a PDF page (must be verified by someone with the PDF)
> Page pass done 24 Nov 2026 (§3 of `spec-traceability.md`); sandbox Swagger cross-check 2 Dec 2026 (§4, P0.S.6).
Page refs exist only for D-04/D-05 (pp. 105, 119-120, 164-167, 172) and D-07 (p. 17). **Everything else needs a page number before use:**
- Auth: token endpoint, OAuth2 password grant, `expires_in` (O-03)
- Search: `PlayerInfo?$search=CardSwipe=` / `IdPrintedOnCard=` / FirstName / LastName / Phone / Email, plus input format (O-15)
- Profile: `PlayerInfo/{id}?$select=accounts`, PreferredName, Tier field name
- Validation flags: PlayerActive, PlayerStop, IdLost, IdActive + expiry, AccountFrozen, PlayerPrivacy, PinProtected
- Balances: AccountBalance, AccountAvailability, AccountLimitBalance / RunningTotal (O-02), account type identifiers (Point vs Comp)
- `PropertyInfo/Setting/{settingName}`: `PtsPerDollar`, `TimeRollover` (EndOfDay), `Server.TimeZone` (sandbox V-14, O-37)
- Posting body: TransactionType, Amount sign (O-13), Comment max length, CompLocId, ReferenceTransactionId, audit-user field, GamingDate field
- `…/Transactions/ExternalTransactions/{id}` lookup: path, 404 semantics
- HTTP 301 merged-player response format
- Error bodies for each `PlayerSystemError` (O-04)
- **Rate limits / concurrency limits** of nConnect (not covered by any O-xx), plus a list-by-day query for the reconciliation orphan scan

### D. Design gaps not covered by current docs
| # | Gap | Proposal (decision needed) |
|---|---|---|
| D1 | Crash between ledger PENDING and the nConnect answer | Startup/periodic sweeper resolves PENDING through FindPosting (not only at nightly reconciliation) |
| D2 | Two devices paying the same check concurrently means eligible amount is double-allocated | Serialize per check GUID (PostgreSQL advisory lock / row lock) |
| D3 | Item on the check not found in synced menu data (added today) | Per-property fallback (reject vs default eligibility) plus an on-demand menu refresh. Decision for ECL. |
| D4 | Gateway posted, but Toast timed out and removed the payment (REDEEM not retried for loyalty; tender undocumented) | Reconciliation E1 auto-credit. Faster intraday detection through the webhook. |
| D5 | Opaque token key rotation | Versioned key ring. Old tokens stay valid for one business day. |
| D6 | Data retention for ledger, webhook inbox, logs | Open item for ECL (gaming/financial regulation) |
| D7 | Admin page identity source and UI technology | Open item for ECL IT / architect. Not assumed. |
| D8 | IIS/WAF must never send 3xx (Toast rule) | No HTTP→HTTPS redirect or trailing-slash redirect on the Toast paths. Include in hosting config tests. |
| D9 | `ERROR_INVALID_TOKEN` for bad API key | Add to the middleware (B2 table) |

**Resolved by (applied 23 Nov 2026):** D1 → D-27 · D2 → D-28 · D3 → O-32 · D4 → D-29 · D5 → D-30 · D6 → O-30 ·
D7 → O-31 · D8 → D-31 · D9 → D-22. Traceability ground rule → D-21. Section C (nConnect) → O-29 added; the rest
stays task P0.S.3.

### E. Assumptions removed from rev. 1
Dev tunnel for the spike, Testcontainers, "2 devs" in the schedule, Admin UI framework, the token encryption
algorithm, the Labor/discount sync in Phase 1, STORED_VALUE, "max 4", capped payment amounts. Each is now either
a task to decide or an open item.

### New open items
Added to `scope.md` §11 on 23 Nov 2026: O-23 LOYALTY_TRANSFER, O-24 loyalty message
display, O-25 TenderPayment `type`, O-26 reconciliation match key, O-27 webhook signature timestamp, O-28 loyalty
static key vs JWT, O-29 nConnect limits & list-by-day query, O-30 data retention, O-31 admin identity & UI stack,
O-32 unsynced menu items. O-06 retired.

---

## Phase 0 – Feasibility, spec baseline & foundations (weeks 1–2)
Exit: Toast sandbox → gateway → nConnect test, LOYALTY_INQUIRE + LOYALTY_REDEEM end-to-end, < 500 ms avg;
traceability matrix covers every item used by the Phase 1 handlers, or each missing item has an O-xx.

### P0.S Spec baseline (new, first)
| ID | Task |
|---|---|
| P0.S.1 | ✅ 23 Nov 2026 – 7 Toast specs pinned by URL + date + SHA-256 (not committed) in `docs/spec-traceability.md` §1 |
| P0.S.2 | ✅ 23 Nov 2026 – `docs/spec-traceability.md` created: Toast rows T-01…T-38, nConnect rows N-01…N-16 |
| P0.S.3 | ✅ 24 Nov 2026 – page pass over list C: N-01…N-16 have pages in `spec-traceability.md` §3. Gaps (JSON shapes, codes, connection data, PointsPerDollar setting) became O-34…O-37; O-02, O-03, O-04, O-13, O-29 updated. |
| P0.S.4 | ✅ 23 Nov 2026 – scope.md / UC-01…04 updated per B1–B14 and D1–D9; D-21…D-32 and O-23…O-32 added; O-06 retired. |
| P0.S.5 | ✅ 24 Nov 2026 – separate loyalty / tender code enums from the pinned specs (T-09, T-10, D-22), with wire-name tests in `Contracts.Toast.Tests`. Loyalty `message` field not in the 1.1.0 schema → O-33. |
| P0.S.6 | ✅ 2 Dec 2026 – nConnect sandbox Swagger exported (no calls made) to `docs/nconnect/`, pinned by SHA-256, and N-01…N-16 cross-checked in `spec-traceability.md` §4. Field names/types now known (O-34 mostly answered); O-02, O-13, O-36, O-37 narrowed; PDF ↔ Swagger conflicts became O-38 (search syntax) and O-39 (`isidempotent`). |
| P0.S.7 | ✅ 2 Dec 2026 – manual sandbox calls (`spec-traceability.md` §5): token flow + sandbox Realm, `$search=IdPrintedOnCard`, `PlayerStop`. 3 Dec 2026: V-5 `propertyinfo/Accounts` and V-6 `$search=CardSwipe=` and V-7 `playerinfo/{playerId}` captured with bodies (search and player shapes answered; card and PIN / privacy data not returned, O-41, closed by D-37) and V-8 `playerinfo/{playerId}/Card` (card status source; `CardSwipe` matches `Track1`). Next capture must save responses (status, headers, masked body) and cover player by ID, accounts, type lists, settings and a duplicate `isidempotent` posting. |

### P0.A External confirmations (in parallel)
| ID | Task |
|---|---|
| P0.A.1 | Toast: sandbox, static API keys (sandbox/prod), Orders webhook subscription (O-09), plus O-15 (swipe value format, tested in P0.C.3), O-26, O-27, O-33, O-49–O-51 (closed: O-18, O-25 by D-38; O-23, O-24, O-28) |
| P0.A.2 | Aristocrat: nConnect test env, service account, test players/cards (O-05), plus O-01–O-04, O-13, O-15, O-29, O-34–O-39, O-42 (high priority with O-02, D-38). Sandbox Swagger received 2 Dec 2026 (P0.S.6). |
| P0.A.3 | ECL: O-12, O-19–O-21, O-30, O-31; ECL approval of D-19 (PIN-protected players); O-47 (asked by email 15 Dec 2026; O-10 answered 22 Dec 2026, D-45); explain D-38 to Charline Padgett (scope §9); confirm the O-54 rule after the test |
| P0.A.4 | ECL IT: DMZ VMs ×3, PostgreSQL, reverse proxy/WAF, public cert, Toast IP allow-list, jump box |

### P0.B Solution scaffold
| ID | Task |
|---|---|
| P0.B.1 | ✅ 23 Nov 2026 – NuGet list approved; xUnit v3; local PostgreSQL for DEV and DB tests |
| P0.B.2 | ✅ 24 Nov 2026 – Create solution per D-18 (Application, Contracts.Toast, Adapters.NConnect, Infrastructure, Api, Workers + mirrored tests). Update CLAUDE.md layout. |
| P0.B.3 | ✅ 24 Nov 2026 (+ `Directory.Packages.props`, `.gitattributes`; tests on Microsoft.Testing.Platform via `global.json`) – `Directory.Build.props` (net10.0, C# 14, nullable, warnings as errors), `.editorconfig`, `global.json`, `.gitignore` (nConnect PDF guard) |
| P0.B.4 | ✅ 24 Nov 2026 – Shared kernel: `Result<T>`, `Error`, `Money` (half-even cents), `Points` (long), clock |
| P0.B.5 | 🔒 CI workflow: build `-warnaserror` + unit tests – **deferred** (23 Nov 2026) |

### P0.C Feasibility spike
| ID | Task |
|---|---|
| P0.C.1 | ✅ 24 Nov 2026 (`Contracts.Toast/Loyalty`, `/Tender`; specs re-verified by SHA-256) – 📄 DTOs for INQUIRE, SEARCH_CONFIG, SEARCH, RETRIEVE_PAYMENTS, REDEEM from the pinned specs only, plus an empty RETRIEVE_DISCOUNTS reply (no discounts offered; T-39) |
| P0.C.2 | 📄 nConnect token, player search, accounts, idempotent POST (only page-verified calls). **Token done 24 Nov 2026** (`Adapters.NConnect/Auth`: password grant per p. 17, in-memory cache, background renewal, bearer handler; `BaseUrl` option added for the v1 sandbox base, O-35). **Unblocked by the Swagger (§4):** DTOs for `PlayerInfo`, `PlayerProfile`, `PlayerAccountBalance`, `PlayerAccount`, `PlayerBalance`, `PlayerStop`, `Transaction`, `PropertySetting`, `PropertyAccount`, `PropertyTransactionType`, `PlayerCard` (V-8), and the GET calls for player by ID, cards, accounts, settings, account/transaction types. AccountType / TransactionType codes become per-property configuration (no defaults), so O-36 / O-13 block go-live values, not code. Card-swipe and printed-number search verified (V-2, V-6). ⛔ Name / phone / email search (O-38), swipe-data format (O-15), POST response and idempotency (O-39, O-34), errors (O-04); running it end to end needs network access to the sandbox host. |
| P0.C.3 | Deploy to the DEV server behind the reverse proxy (TLS 1.2+, no 3xx). Run INQUIRE + REDEEM from the Toast sandbox. Swipe a Nash test card on a Toast device: record the format of `loyaltyIdentifier` (never the value) and whether later requests carry our identifier or the swiped value (O-15). On checks with a loyalty discount, do: a voided check, a voided item, a full-check refund, a full refund of a check fully covered by the discount (O-49), a refund of only the card part of a mixed check (O-54) and a discount removal after reopening. On a taxable check, confirm that Toast calculates tax after the loyalty discount, so the guest pays no tax on the discounted amount (T-51, D-45). For each, record whether LOYALTY_REVERSE is sent, whether its `transactionId` is the REDEEM or the ACCRUE, and whether the discount stays on the check. |
| P0.C.4 | Measure latency per hop. Write the per-request time budget (O-08) as a D-xx. |

---

## Phase 1 – Core player tenders (weeks 2–10)
Exit: agreed Toast test cases pass; ECL UAT sign-off; pilot outlet live at The Nash.

### P1.1 Domain, ports & configuration (D-18)
| ID | Task |
|---|---|
| P1.1.1 | 🟡 15 Dec 2026 lookup types; 28 Dec 2026 debit types (`PostingRequest`, `PostingAmount`, `Posting`, `PostingLookup`, `PostingErrors`); credit types with UC-04 – Domain types (PlayerIdentifier, PlayerRef, PlayerBalances, PostingRequest, CreditRequest, Posting, IdempotencyKey, PlayerSystemError) |
| P1.1.2 | 🟡 15 Dec 2026 `IPlayerLookup`; 28 Dec 2026 `IValuePosting` (debit + lookup) and `IPlayerSystemResolver.GetPosting` – Ports + `IPlayerSystemResolver` (keyed DI) |
| P1.1.3 | ✅ 15 Dec 2026 (`tests/Shared`, lookup) – In-memory fake adapter |
| P1.1.4 | ✅ 15 Dec 2026 for lookup (`PlayerLookupContractTests`) – Abstract `PlayerSystemContractTests` |
| P1.1.5 | 🟡 15 Dec 2026, UC-01 settings in appsettings (D-40) – Per-property config model: routing, PlayerSystem key, alt-payment GUID → tender kind, outlet → CompLocId, nConnect AccountType for Point / Comp (O-36 closed: sandbox `"1"` / `"2"`, string) and TransactionType for each posting kind (O-13), eligibility defaults, policy flags |
| P1.1.6 | 🟡 15 Dec 2026, all but the tender check – Options validation + startup validation (unknown key, tenders on a non-idempotent adapter) |
| P1.1.7 | ✅ 15 Dec 2026 (D-42) – Opaque token service with a versioned key ring (D5). Algorithm chosen and recorded as D-xx. |

### P1.2 Persistence
| ID | Task |
|---|---|
| P1.2.1 | 🔒 Schema approval incl. D-18 neutral ledger columns. **Proposal written 17 Dec 2026, waiting for approval:** `docs/ledger-schema-proposal.md` |
| P1.2.2 | Ledger + status machine PENDING/POSTED/REVERSED/FAILED/REJECTED, rejection reason (e.g. `PIN_PROTECTED`, D-19), eligible total (D-43), audit |
| P1.2.3 | Idempotency store (unique Transaction-GUID + Type; keyed hash of loyaltyIdentifier; stored response). Repeat: same player → stored response; different player → refused, not posted, logged (D-05). Tests: card value then token of the same player; a different player |
| P1.2.4 | ExternalTransactionId generator (≤ 20 chars, D-05). Deterministic reconciliation credit id. |
| P1.2.5 | **Required before UAT: replaces the configuration files (D-40).** Property config tables + change audit |
| P1.2.6 | Reference data: restaurants, revenue centers, alt payment types, menus/items/groups/itemTags |
| P1.2.7 | Webhook inbox (dedupe on event guid), orders store (upsert by order GUID), reconciliation tables |
| P1.2.8 | Initial migration + migration bundle. DB integration tests (approach from P0.B.1). |

### P1.3 nConnect adapter (each task 📄 against list C and `spec-traceability.md` §4)
| ID | Task |
|---|---|
| P1.3.1 | ✅ 15 Dec 2026 – Options + typed client |
| P1.3.2 | Token provider with background renewal (O-03 closed for the sandbox: `expires_in` 86399, V-10) |
| P1.3.3 | 🟡 15 Dec 2026, reads only – Polly v8: ~2 s attempt timeout, GET retry with jitter, POST retry only idempotent, breaker, background bulkhead (limits ⛔ O-29) |
| P1.3.4 | 🟡 15 Dec 2026, all but the 301 (O-04) – Player search + 301 merge handling (CardSwipe / IdPrintedOnCard syntax verified, V-6; ⛔ O-15 swipe-data format, O-04 301 format; O-38 closed by V-11). Name mapping from `PlayerProfile.FirstName` / `LastName1` (`LastName2` use to be agreed in UC-01). |
| P1.3.5 | ✅ 15 Dec 2026 (one `$select=accounts` call, V-11) – Profile/accounts + validation flags (PinProtected → reject per D-19): `GET PlayerInfo/{playerId}`, `…/Accounts`, `…/PlayerStop`; flags and fields per §4 N-07…N-09 |
| P1.3.6 | 🟡 15 Dec 2026, in memory; `TimeRollover` not read until O-37 is confirmed – Property cache: `propertyinfo/Setting/{settingName}` for `PtsPerDollar` (PointsPerDollar), `TimeRollover` (EndOfDay) and `Server.TimeZone` (Windows time-zone ID; `Profile.TimeZone` is empty in the sandbox). Setting names from V-14; ⚠ O-37 awaits Aristocrat's confirmation that `TimeRollover` is the gaming-day boundary. Read by name only, never the full list (O-46). PointsPerDollar accepted only as a multiple of 100; otherwise keep the last good rate and raise an alert (D-33). |
| P1.3.7 | ✅ 28 Dec 2026 on WireMock (`Postings/NConnectValuePosting`, own HTTP client without retry; `PostingTimeout` option) – Idempotent POST (O-39 closed, V-13: 201 / 200, TransactionId from `Location`, Withdraw `"5"` / Deposit `"2"`, positive Amount; ⛔ O-13 CompLocId; limits per D-48; never re-sent after a timeout, D-46). `Amount` is a JSON double: convert from `Money` explicitly and test the cents. |
| P1.3.8 | ✅ 28 Dec 2026 on WireMock (`PostingLookup`; 404 E20041 = not posted, V-14) – FindPosting by ExternalTransactionId (`…/Accounts/{accountId}/Transactions/ExternalTransactions/{id}` → `Array[Transaction]`; ⛔ O-34 not-found behavior). Timeout returns Unknown. |
| P1.3.9 | 🟡 15 Dec 2026, reads only – Error mapper → PlayerSystemError (⛔ O-04; undocumented → SystemUnavailable) |
| P1.3.10 | Daily-limit source behind a port (D-48): the player system's remaining limit when it provides one (⛔ O-02: candidate data is `PlayerBalance.AccountLimitBalances` + `propertyinfo/ClubRanks` RankLimits; off until confirmed), otherwise the per-property limit from settings, working like the OASIS rank limits (D-49): per rank, per transaction and per gaming day, minus what the player spent that day per OASIS transactions; Points and Comps |
| P1.3.11 | DI registration + metrics/tracing/redaction decorators |
| P1.3.12 | 🟡 15 Dec 2026, UC-01 reads (package `WireMock.Net.Minimal`) – WireMock simulator built from the Swagger models (§4) and the documented PDF examples. Contract suite green. |
| P1.3.13 | Startup / sync check: read `propertyinfo/Accounts` and `propertyinfo/TransactionType`; alert and refuse tenders if a configured AccountType / TransactionType code is missing or inactive. Match the AccountType by both code and `AccountName`. `AccountActive` may be absent: V-5 did not return it, so treat absent as unknown and log it, not as inactive. |

### P1.4 Toast inbound pipeline
| ID | Task |
|---|---|
| P1.4.1 | 🟡 15 Dec 2026, loyalty part – 📄 Full Loyalty 1.1.0 DTOs from the pinned spec (🔒 Toast-facing contract). Check items and discounts added 17 Dec 2026. Tender part dropped, DTOs removed (D-38) |
| P1.4.2 | ✅ 15 Dec 2026 – Auth middleware behind `IInboundAuthenticator` (D-34). Phase 1 implementation: bare static key, old + new during rotation, failure → `ERROR_INVALID_TOKEN`. A JWT implementation is added only if Toast requires it (O-28), selected per environment by config, with no handler change. |
| P1.4.3 | ✅ 15 Dec 2026 – Restaurant allow-list → `ERROR_INVALID_RESTAURANT`. Correlation ID = Toast-Transaction-GUID. |
| P1.4.4 | ✅ 15 Dec 2026 for loyalty – Validation → `ERROR_INVALID_INPUT_PROPERTIES`. Unknown or unsupported type (incl. LOYALTY_TRANSFER) → HTTP 400 + `ERROR_INVALID_TOAST_TRANSACTION_TYPE`, each occurrence logged (D-22). HTTP 200/400/500 per spec. |
| P1.4.5 | ✅ 15 Dec 2026 for loyalty – Deadline token (4.5 s hard cut-off) |
| P1.4.6 | ✅ 15 Dec 2026 for loyalty – Table-driven dispatcher (type × tender kind) |
| P1.4.7 | Idempotent replay for the Loyalty API (B11) |
| P1.4.8 | 🟡 15 Dec 2026, loyalty table – Error catalogue: separate loyalty and tender tables. Staff text only via tender `errorDetails.errorMessage`; loyalty `message` is for logs only, never relied on for staff (D-22). |
| P1.4.9 | Per-check serialization (D2) |

### P1.5 Toast API client & reference-data sync
| ID | Task |
|---|---|
| P1.5.1 | 🟡 Toast Authentication client + typed clients, honoring documented rate limits. Toast API credentials requested, not received yet (28 Dec 2026). **29 Dec 2026:** login (T-58) with token cache, bearer handler and Menus client (T-59) in Infrastructure (`AddToastApi`), tested against a stub; retry honours 429 / Retry-After (T-34). Still to do: sandbox check with real credentials and the Toast API host per environment. |
| P1.5.2 | 🟡 Sync Restaurants (timeZone, closeoutHour), Configuration (revenue centers, alternate payment types), Menus V2 (itemTags, groups). **29 Dec 2026, Menus V2 done:** tables `menu_sync` / `menu_item` (migration `MenuData`, ledger-schema-proposal.md Part 2), `MenuSync` (reads `/menus` only when `/metadata` changes; a failure keeps the last good copy), tag names per property (`PointsEligibleTag`, `CompsEligibleTag`), `IMenuEligibilitySource` for offers. Workers job `MenuSyncService`, off (`MenuSync:Enabled`) until the credentials arrive. Restaurants and Configuration: not started. |
| P1.5.3 | Scheduling + on-demand refresh (D3). Sync health. |
| P1.5.4 | Workers host as a Windows Service |

### P1.6 Rules engine
| ID | Task |
|---|---|
| P1.6.1 | ✅ 15 Dec 2026 – Routing + identifier resolution order |
| P1.6.2 | 🟡 15 Dec 2026, points → $ – Points ↔ $ with the OASIS PointsPerDollar rate (expected 100:1, one point = one cent, no rounding); never show more dollars than the player can spend (D-33) |
| P1.6.3 | 🟡 28 Dec 2026, calculation (`Offers/EligibleTotal`, D-50; menu port `IMenuEligibilitySource`); menu sync with P1.5 – Eligibility (D-13): no tags → whole check; tags → only items tagged directly or through their group. Never read menu → no offer. Modifiers follow the parent. Exclusions. Tax never included (D-38, D-45). Alert when the mode changes. |
| P1.6.4 | 🟡 28 Dec 2026, offer amount (`Offers/OfferAmount`: eligible − other offer, balance, limits); REDEEM-side check with P1.8.3 – Allocation between the points and comps offers: together never above the eligible total |
| P1.6.5 | Business date → gaming day (Toast timeZone/closeoutHour + OASIS EndOfDay) |
| P1.6.6 | ✅ 15 Dec 2026 – Display text from per-property template (D-11), privacy suppression, balances only for swipe/keyed lookup (D-20) |

### P1.7 UC-01 Player lookup
| ID | Task |
|---|---|
| P1.7.1 | ✅ 15 Dec 2026 on simulators; offers from a separate component (D-39) – LOYALTY_INQUIRE (pointsBalance as string, offers [], maxRedemptions 0) |
| P1.7.2 | ✅ 15 Dec 2026 on simulators – LOYALTY_SEARCH (404 + ERROR_ACCOUNT_INVALID when none) |
| P1.7.3 | ✅ 15 Dec 2026 on simulators; REDEEM and REVERSE in their own handlers (D-39) – REDEEM/ACCRUE/REVERSE return ACCEPT without posting. SIGNUP → `ERROR_ACCOUNT_INVALID` (D-20). TRANSFER → HTTP 400 + `ERROR_INVALID_TOAST_TRANSACTION_TYPE`, logged (D-22). Codes from the loyalty table only; `message` for logs only. |
| P1.7.4 | **Dropped (D-38).** TENDER_SEARCH_CONFIG |
| P1.7.5 | **Dropped (D-38).** TENDER_SEARCH |
| P1.7.6 | 🟡 15 Dec 2026, redaction tests done – Redaction test. Tick UC-01 AC (as revised for B3). |

### P1.8 UC-02 / UC-03
| ID | Task |
|---|---|
| P1.8.1 | **Dropped (D-38).** RETRIEVE_DISCOUNTS |
| P1.8.2 | 🟡 29 Dec 2026, built and tested (`Offers/CheckOfferProvider`); registered in the Api with the REDEEM posting (P1.8.3), which judges redemptions by the same rules; limits from `Offers/ConfiguredOfferLimits` since P1.8.5 / P1.8.6 (D-54). Limits come through `IOfferLimitSource` (P1.8.4). – Offers in LOYALTY_INQUIRE: points and comps, `selectionType` CHECK, amount set by the gateway, recalculated when Toast sends INQUIRE again; `maxRedemptions` per D-32; redemptions sent back are kept or rejected (T-45); no offers after a name / phone / email search; private players get offers (D-51). Less than the maximum ⛔ O-47. |
| P1.8.3 | 🟡 29 Dec 2026, built and registered (`Loyalty/LoyaltyRedeemHandler`, `Persistence/PostgresCheckLock`, D-52); the offers (P1.8.2) are registered with it, but limits from `Offers/ConfiguredOfferLimits` since P1.8.5 / P1.8.6 (D-54). Still open: a ledger row for a PIN rejection (D-19); the alert on a negative balance after posting (D-36: the posting answer carries no balance). – LOYALTY_REDEEM pipeline: idempotency → lock → resolve → eligibility → validate → PENDING → post → POSTED → store response. One posting per redemption, points and comps posted in parallel (D-47); always ACCEPT, failures in `rejectedRedemptions`. |
| P1.8.4 | ✅ 29 Dec 2026 (`LoyaltyRedeemHandler` lookup; `Ledger/PendingPostingSweeper`; Workers `Postings/PendingSweepService`, D-53). Returning a debit found late is the safety net (UC-04). – Timeout path (D-46): Unknown → FindPosting; found → POSTED; not found or unknown → rejected to Toast, entry stays PENDING; never re-sent. PENDING sweeper (D-27): found → POSTED (safety net returns it, D-29), still not found after a grace period → FAILED. |
| P1.8.5 | ✅ 31 Dec 2026: offer (P1.8.2), posting (P1.8.3, P1.8.4) and points limits per property and rank (`Offers/ConfiguredOfferLimits`, D-54), tested end to end (P1.8.8); no points limit configured for The Nash. – Points offer and posting |
| P1.8.6 | 🟡 29 Dec 2026, built and tested: the per-property limit (D-48, D-49) with today's spending read from OASIS (`NConnectPlayerLookup.GetSpentTodayAsync`, D-54); The Nash comps $500 per gaming day. The OASIS-provided limit waits for O-02. – Comps offer and posting (daily limit caps the offer: OASIS when provided, else per-property limit, D-48, D-49; over limit → `rejectedRedemptions`) |
| P1.8.7 | **Dropped (D-38).** GRATUITY: points and comps never pay tips (D-12) |
| P1.8.8 | ✅ 31 Dec 2026 (`Loyalty/PayWithPointsAndCompsAcceptanceTests`: INQUIRE → REDEEM with the real offers, limits and posting). UC-02 / UC-03 AC ticked except latency (P1.14.3) and the OASIS-provided limit (O-02). – Tests for points, comps and other payments on one check. Tick UC-02/03 AC. |

### P1.9 UC-04
| ID | Task |
|---|---|
| P1.9.1 | LOYALTY_REVERSE: credit only if `transactionId` is a REDEEM we posted, once per redemption; ACCRUE → ACCEPT without posting. Unknown → ERROR_TRANSACTION_DOES_NOT_EXIST. |
| P1.9.2 | Credit timeout path. REVERSE before REDEEM finished. |
| P1.9.3 | Webhook endpoint: signature (⛔ O-27), 2xx < 2 s, inbox, dedupe on event guid |
| P1.9.4 | Inbox processor: orders upsert, employee fill (D-10), full-check refund detection (⛔ O-49; needed only if Toast does not reverse the REDEEM) |
| P1.9.5 | ordersBulk polling (pageSize ≤ 100, rate limits) |
| P1.9.6 | Auto-credit within the safe limit, else review queue. Match key ⛔ O-26. |

### P1.10 Nightly reconciliation
| ID | Task |
|---|---|
| P1.10.1 | Scheduler per property (closeout + buffer). D-1/D-2 look-back. Re-run safe. |
| P1.10.2 | Collectors: ordersBulk, ledger, FindPosting. Orphan scan ⛔ O-29. |
| P1.10.3 | Classifier M, E1–E7 |
| P1.10.4 | Auto-fix credit-only (⛔ O-19) |
| P1.10.5 | Report (⛔ O-19) |

### P1.11 Admin API & page (⛔ O-31 for identity source and UI stack)
| ID | Task |
|---|---|
| P1.11.1 | AuthN/AuthZ roles (Admin, Finance, ReadOnly) |
| P1.11.2 | Config CRUD + audit; display template validated on save (unknown placeholders rejected, max length, D-11) |
| P1.11.3 | Review queue + reconciliation re-run |
| P1.11.4 | Ledger search (masked), sync status, health |
| P1.11.5 | UI pages |

### P1.12 Observability & security
| ID | Task |
|---|---|
| P1.12.1 | 🟡 15 Dec 2026, Api only – Serilog + PII/swipe/token redaction |
| P1.12.2 | OpenTelemetry (exporter ⛔ O-20) |
| P1.12.3 | Health checks (DB, token, breaker, sync freshness, webhook backlog) |
| P1.12.4 | Alerts |
| P1.12.5 | DPAPI secret provider |

### P1.13 Hosting, CI/CD & DR (🔒 all)
| ID | Task |
|---|---|
| P1.13.1 | IIS in-process, AlwaysRunning + Preload, TLS 1.2+, **no 3xx on Toast paths** (D8). Workers service. |
| P1.13.2 | WAF + allow-list (9 prod / 4 sandbox Toast IPs). Internal rules to nConnect. |
| P1.13.3 | Self-hosted runner, WinRM HTTPS deploy, folder-switch rollback, health gate |
| P1.13.4 | Environment approvals + migration bundle |
| P1.13.5 | WAL/PITR, snapshots, DR drill. Retention per O-30. |

### P1.14 Testing, certification & go-live
| ID | Task |
|---|---|
| P1.14.1 | 🟡 15 Dec 2026, loyalty (`tests/postman`) – Postman Toast simulator built from spec examples |
| P1.14.2 | Contract tests vs pinned OpenAPI + traceability-matrix completeness check |
| P1.14.3 | Load test 500 ms / 5 s with injected nConnect latency |
| P1.14.4 | Security tests (auth, signature tamper, PII log scan, TLS, no-3xx) |
| P1.14.5 | Toast sandbox test cases (the certification checklist is not published, so request it from Toast in P0.A.1). Include: does the POS show loyalty `ERROR` text to staff? (doc contradiction noted in O-24) |
| P1.14.6 | Operations runbook |
| P1.14.7 | ECL UAT sign-off |
| P1.14.8 | Pilot outlet go-live + hypercare |

### Indicative sequence (staffing not assumed)
Wk 1–2 P0 · 3 P1.1–P1.3 · 4 P1.3–P1.5 · 5 P1.6–P1.7 · 6 P1.8 · 7 P1.9, P1.12 · 8 P1.10, P1.11, P1.13 · 9 P1.14.1–5 · 10 UAT + pilot.
Critical path: P0.S (matrix) + Toast/nConnect access → adapter → loyalty offer / redeem / reverse handlers → certification.
Answers to O-02, O-04, O-13, O-15, O-26, O-27, O-42 are needed by week 4.

## Phase 2 – Kentucky property (coarse)
P2.1 Kentucky onboarding (⛔ O-12) · P2.2 Finance report sign-off · P2.3 Second player-system adapter only if O-21 names one.

---

## Verification
- Plan: every UC acceptance criterion maps to a P1.7–P1.9 task. Every O-xx is attached to a ⛔ task. Every Toast/nConnect item
  used by a task has a matrix row (P1.14.2 enforces this in CI).
- Per task: `dotnet build Plana.Toast.Gateway.sln -warnaserror`, `dotnet test`. Handlers are also exercised with the Postman collection against DEV with WireMock nConnect.
- Phase gates: P0 = sandbox E2E < 500 ms + matrix complete. P1 = load + security + Toast test cases + ECL UAT.
