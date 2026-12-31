# UC-02 Pay with points

| Field | Value |
|---|---|
| Status | In scope |
| Phase | 1 |
| Toast API | Loyalty API 1.1.0 (`POST /toast/loyalty`) |
| Decisions | D-03, D-04, D-05, D-10, D-12, D-13, D-15, D-19, D-22, D-23, D-27, D-28, D-29, D-32, D-33, D-36, D-38, D-39, D-46, D-47, D-48, D-49, D-50, D-51, D-52, D-53, D-54 |
| Open items | O-01, O-04, O-08, O-13, O-42, O-47 (closed: O-16 → D-33; O-17, O-32 → D-13; O-18, O-25 and O-48 → D-38; O-10 → D-45; O-45 → D-46) |

> **Implementation: Toast Loyalty API (D-38, accepted 16 Dec 2026).** The earlier tender design is kept at the end as
> history only.

## Goal
Staff apply the player's points to a check as a **check-level loyalty discount** to cover all or part of it, combined with
comps and any payment method. Every discount is posted to OASIS as a debit on the player's Point account.

## Actors
- **Primary:** F&B staff · **Systems:** Toast POS, gateway, OASIS via nConnect, PostgreSQL ledger

## Preconditions
- Player identified by LOYALTY_INQUIRE (UC-01)
- Menu data synced (Menus V2); "Points eligible" tags are optional (D-13)
- Points TransactionType and outlet mapping (CompLocId) configured for the property (O-13)

## Main flow
1. **Lookup:** staff swipe the card; LOYALTY_INQUIRE identifies and validates the player (UC-01).
2. **Offer:** the gateway returns a points offer (`selectionType` CHECK, unique `identifier`). `amount` = lowest of the
   points-eligible total and the available points in $ (D-33, D-36), less any comp offer already applied to the same
   items. If the amount is zero, no applicable offer is returned.
3. **Apply:** staff select the offer and the POS applies it as a discount on the check. The rest, including tax and
   tip, is paid with another payment method.
4. **Re-check:** Toast sends LOYALTY_INQUIRE again at payment; the gateway recalculates the amount or rejects the offer.
5. **LOYALTY_REDEEM** (when payment starts): lock per check (D-28) → replay check (D-23) → PIN re-check (D-19) → balance
   read again from OASIS (D-36) → the offer rules again, limits included (D-51) → ledger PENDING with a unique
   ExternalTransactionId → Withdraw `"5"` on the Point account, idempotent (D-05) → ledger POSTED with the OASIS
   TransactionId → answer saved (D-52).
6. **Response:** always ACCEPT. A redemption that fails or is refused is returned in `rejectedRedemptions` with its
   `appliedDiscountGuid`, and the POS removes it.
7. A PENDING entry left by a crash is resolved by the sweeper (D-27). A debit whose discount is not on the check is
   returned by the safety net / reconciliation E1 (D-29).

**Eligible total:** selections not voided, not deferred, not HOUSE_ACCOUNT_PAY_BALANCE, eligible for points (D-13: the
whole check when the menus have no "Points eligible" tag; otherwise only items tagged directly or through their menu group;
no offer if the menu was never read; modifiers follow the parent), never including tax (D-45). Computed from documented
fields only (D-50): `preDiscountPrice` of those items, minus the item discounts on them that are not ours, minus every
check-level discount that is not ours (in full). Our own discounts are left out, so the amount does not change when Toast
asks again during payment. Modifiers are not added (`price` already includes them; `preDiscountPrice` is not documented).

## Alternate flows
- **A1 Balance dropped since the lookup** → redemption in `rejectedRedemptions`; nothing posted (D-36).
- **A2 Nothing eligible, or no points** → no applicable offer.
- **A3 Check changed after the offer** → amount recalculated on the next LOYALTY_INQUIRE.
- **A4 nConnect timeout** → look the posting up by ExternalTransactionId, never re-send the POST (D-05, D-46, O-08).
  Found → accepted (POSTED). Not found or unknown → redemption in `rejectedRedemptions`; the entry stays PENDING until
  the sweeper confirms it (D-27); a late debit is returned by the safety net (D-29).
- **A4b Points and comps on the same REDEEM** → both postings sent in parallel; each accepted or rejected on its own (D-47).
- **A4c Points limit** → when a points limit applies (from OASIS, or configured per property and club rank, D-48 /
  D-49), it caps the offer; over the limit at payment time → redemption in `rejectedRedemptions`; nothing posted.
- **A5 Toast resend (same GUID)** → stored response; no new posting (D-23).
- **A6 Account frozen or PIN-protected at payment time** → redemption in `rejectedRedemptions`; nothing posted.
- **A7 Guest wants to use less than the maximum** → not documented by Toast (T-44); open O-47.
- **A8 Void or refund** → UC-04.

## Field mapping
| Toast field | nConnect / OASIS | Rule |
|---|---|---|
| header Toast-Transaction-GUID | Ledger key → ExternalTransactionId | ≤ 20 chars, unique; one per redemption |
| checkTransactionInformation.loyaltyIdentifier | PlayerID | Opaque token or card value (UC-01, O-15) |
| Redemption amount ($) | Amount in points | × PointsPerDollar (D-33), always positive (O-13) |
| Redemption `appliedDiscountGuid` | Ledger | Link to the discount on the check (O-26) |
| Check number + outlet | Comment | Audit text (D-10) |
| — | TransactionId | Stored for voids, refunds and reconciliation |

Toast sources: `spec-traceability.md` T-41 to T-52.

## Data recorded (ledger)
Toast order / check / transaction GUIDs · `appliedDiscountGuid` · ExternalTransactionId · OASIS TransactionId ·
PlayerID · account · points and $ amount · eligible total (D-43) · status · timestamps ·
employee (filled later from the Orders API, D-10).

## Acceptance criteria
Checked 31 Dec 2026 by tests (P1.8.8): `PayWithPointsAndCompsAcceptanceTests`, `LoyaltyRedeemTests`,
`CheckOfferProviderTests`, `EligibleTotalTests`. Cash and card are not seen by the gateway (the Loyalty check carries no
payments); Toast collects what the discounts leave.

- [x] Points cover all or part of the eligible amount of a check
- [x] Points combined with comps, cash and card on the same check works; points and comps together never exceed the
      eligible total
- [x] Without tags the whole check counts; with tags only tagged items count; a menu never read gives no offer (D-13)
- [x] Toast resend never double-posts and returns an identical response
- [x] nConnect timeout never causes a duplicate debit
- [x] A debit that would leave a negative points balance is rejected before posting (D-36)
- [x] Every points discount is linked to one OASIS TransactionId in the ledger; no discount without a debit
- [ ] Average ≤ 500 ms, max < 5 s under load test (P1.14.3; a daily limit adds the spending read, D-54 (6), O-08)

## Superseded: tender flow (history, do not build)
Replaced by D-38 on 16 Dec 2026: the Tender API does not support card swipe (D-02).

### Toast message sequence
| # | Toast message | Gateway action | Response |
|---|---|---|---|
| 1 | TENDER_SEARCH_CONFIG | Tender kind from alternate payment type GUID; allowed search fields | `searchTermNames` |
| 2 | TENDER_SEARCH | Resolve and validate player (UC-01); points converted to $ | Results with opaque `tenderIdentifier`, Available |
| 3 | TENDER_RETRIEVE_DISCOUNTS | No tender discounts (discounts are Toast-native) | `tenderDiscounts = []` |
| 4 | TENDER_RETRIEVE_PAYMENTS | Requested amount must be ≤ eligible items − other player tenders and ≤ available points in $. Never capped (D-24, until O-18) | `tenderPayments[]` {name, identifier, type (O-25), amount, tipAmount, paymentGuid}, or error with the available amount |
| 5 | TENDER_REDEEM | Post the points debit; any `tipAmount` is ignored (D-12) | ACCEPT or error (Toast removes the payment) |
| 6 | TENDER_GRATUITY | Rejected unless the property allows tips on points (D-12) | ERROR_UNABLE_TO_PROCESS_REASON with reason, or gratuity response |
| 7 | TENDER_REVERSE | See UC-04 | — |

### Main flow – TENDER_REDEEM
1. Middleware: API key, restaurant allow-list, validation; correlation ID = Toast-Transaction-GUID.
2. Dispatcher routes by Toast-Transaction-Type and tender kind (alternate payment type GUID) → points handler.
3. **Idempotency:** if Toast-Transaction-GUID + Type + tenderIdentifier is in the ledger, return the stored response (D-23).
   Then take the per-check lock (check GUID) so parallel devices cannot allocate the same items twice (D-28).
4. Resolve player from `tenderIdentifier`; re-check PIN protection (D-19).
5. **Eligible amount:** selections not voided, not deferred, not HOUSE_ACCOUNT_PAY_BALANCE, eligible for points
   (item override → item tag → menu group → property default; items missing from synced menu data per O-32;
   alcohol per jurisdiction; modifiers follow parent),
   net after discounts, tax only if "points pay tax" (O-10); minus amounts already allocated to other player tenders.
6. Validate: amount ≤ eligible amount and ≤ available points in $. The balance is **read again from OASIS here**
   (not cached, not taken from TENDER_SEARCH), because OASIS allows negative balances and will not reject an
   overspend (D-36).
7. Convert $ → points: points = $ × PointsPerDollar with the agreed rounding (O-16).
8. Ledger entry PENDING with a short unique ExternalTransactionId (≤ 20 chars) and allocation per selection.
9. `POST PlayerInfo/{playerId}/Transactions?isidempotent=true` (O-39) on the Point account;
   Comment = "Toast check {displayNumber} – {outlet}"; audit user = gateway service account.
10. 201 (new) or 200 (duplicate) → ledger POSTED with OASIS TransactionId; store response; return ACCEPT.
    If the balance returned after posting is negative (a concurrent spend elsewhere), log, alert and flag the entry
    for the reconciliation review queue; no automatic reversal (D-36).
11. A PENDING entry left by a crash is resolved by the sweeper via the posting lookup (D-27). If Toast timed out and
    removed the payment after OASIS was debited, the safety net / reconciliation E1 returns the value (D-29).

### Alternate flows
- **A1 Insufficient points** (including a balance that dropped since TENDER_SEARCH) → ERROR_INSUFFICIENT_FUNDS with
  available amount in the message; nothing posted (D-36).
- **A2 Amount above eligible items** → ERROR_UNABLE_TO_PROCESS_REASON with the eligible amount in `errorMessage`;
  staff re-enter or use another tender (D-24).
- **A3 Nothing eligible on the check** → reject: "No items on this check can be paid with points".
- **A4 nConnect timeout** → look up `.../ExternalTransactions/{externalTransactionId}`; found = POSTED;
  not found = retry once with the same ID only if the time budget allows (O-08), else FAILED + error.
- **A5 Toast resend (same GUID)** → stored response; no new posting. No Toast retry count is assumed (D-23).
- **A6 Account frozen at payment time** → reject with reason.
- **A7 Tip on points** → only through TENDER_GRATUITY: rejected by default, allowed when the property flag is on;
  `tipAmount` on TENDER_REDEEM is ignored (D-12).
- **A8 Orders API / Online Ordering check or contactless payment** → Tender API not available there.

### Field mapping
| Toast field | nConnect / OASIS | Rule |
|---|---|---|
| header Toast-Alternate-Payment-Type-GUID | Point account | Tender kinds table |
| header Toast-Transaction-GUID | Ledger key → ExternalTransactionId | ≤ 20 chars, unique |
| tenderIdentifier | PlayerID (from opaque token) | — |
| revenueCenter.guid | CompLocId / location id | Outlet mapping |
| check.selections[] (guid, item, price, tax, voided, deferred, selectionType, modifiers) | — | Eligibility and allocation |
| check.payments[] (otherPayment.guid, amount) | — | Subtract other player tenders |
| TenderPayment.amount ($) | Amount in points | × PointsPerDollar, sign per O-13 |
| check.displayNumber + outlet | Comment | Audit text |
| Toast business date | GamingDate | Converted with restaurant timeZone, closeoutHour, OASIS cut-off |
| — | TransactionId | Stored for refunds and reconciliation |
