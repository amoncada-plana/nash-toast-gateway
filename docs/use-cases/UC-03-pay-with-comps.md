# UC-03 Pay with comp dollars

| Field | Value |
|---|---|
| Status | In scope |
| Phase | 1 |
| Toast API | Loyalty API 1.1.0 (`POST /toast/loyalty`) |
| Decisions | D-03, D-04, D-05, D-06, D-10, D-12, D-13, D-15, D-19, D-22, D-23, D-27, D-28, D-29, D-32, D-36, D-38, D-39, D-46, D-47, D-48, D-49, D-50, D-51, D-52, D-53, D-54 |
| Open items | O-01, O-02, O-04, O-08, O-13, O-42, O-47 (closed: O-17, O-32 → D-13; O-18, O-25 and O-48 → D-38; O-10 → D-45; O-45 → D-46) |

> **Implementation: Toast Loyalty API (D-38, accepted 16 Dec 2026).** The earlier tender design is kept at the end as
> history only.

## Goal
Staff apply the player's comp dollars to a check as a **check-level loyalty discount** to cover all or part of it,
respecting the OASIS daily comp limit. Comps never pay tax or tips.

## Actors
- **Primary:** F&B staff · **Systems:** Toast POS, gateway, OASIS via nConnect, PostgreSQL ledger

## Preconditions
- Player identified by LOYALTY_INQUIRE (UC-01)
- Menu data synced; "Comp eligible" tags are optional (D-13)
- Daily limit configured in OASIS: $500 The Nash, $300 Kentucky
- Comp TransactionType and CompLocId per revenue center configured (O-13)

## Main flow
Same as UC-02 (offer → check-level discount → LOYALTY_REDEEM debit), with these differences:

- **Offer amount** = lowest of the comp-eligible total (computed as in UC-02, D-50), the comp balance and the **remaining daily comp limit**, less
  any points offer already applied to the same items. Amounts in $, no conversion.
- **Daily limit (D-48):** the remaining limit from OASIS when it provides one (O-02); otherwise the daily comp limit
  configured per property in the gateway, which works exactly like the OASIS rank limits (D-49): per player and club
  rank, per transaction and per gaming day, counting everything the player spent from the account that day (read from
  OASIS). It caps the offer and is checked again before posting.
  Whether OASIS also counts Withdraw `"5"` postings is still open (O-42).
- **LOYALTY_REDEEM:** Withdraw `"5"` on the Comp account.
- **Points and comps on one check:** two offers, two OASIS postings, each with its own ExternalTransactionId.

## Alternate flows
- **A1 Over daily limit** → nothing posted; redemption in `rejectedRedemptions`; the response is still ACCEPT (D-06).
- **A2 Balance dropped since the lookup** → redemption in `rejectedRedemptions`; nothing posted (D-36).
- **A3 Nothing comp-eligible, or no comps** → no applicable offer.
- **A4 Other cases** (check changed, timeout, resend, frozen or PIN-protected, less than the maximum, void or refund) →
  as UC-02.

## Business rules
- The OASIS daily limit is used when OASIS provides it; otherwise the per-property limit in the gateway (D-48, D-49).
  Whether OASIS enforces it on our postings is open (O-42).
- Comps bank on the player account; expiration is managed in OASIS (no gateway logic).
- Comps cannot pay tax: discounts apply before tax (T-51). Accepted by ECL (D-45): the guest pays no tax on the comped
  amount, and ECL pays the tax on the cost of the comp through its accounting, outside the gateway.
- Comps never pay tips (D-12).
- Gaming day from OASIS (EndOfDay / TimeZone: settings `TimeRollover` and `Server.TimeZone`, V-14, O-37), not Toast businessDate.
- Mobile-app offers already arrive as comp balance; no OASIS offers / coupons handling.

## Field mapping
As UC-02, except: Comp account instead of Point account; Amount in $ (no conversion).

## Acceptance criteria
Checked 31 Dec 2026 by tests (P1.8.8): `PayWithPointsAndCompsAcceptanceTests`, `LoyaltyRedeemTests`,
`CheckOfferProviderTests`, `ConfiguredOfferLimitsTests`, `EligibleTotalTests`.

- [x] Comps cover all or part of the eligible amount of a check
- [x] Comps with points, cash and card on one check works (e.g., $100 check: $25 comps, $10 points, $65 card)
- [x] An over-limit redemption posts nothing and is returned in `rejectedRedemptions`
- [x] Comps never pay tax or tips (offers never include tax, D-45; the Loyalty check carries no tips)
- [x] Without tags the whole check counts; with tags only tagged items count; a menu never read gives no offer (D-13)
- [x] Toast resend and nConnect timeout never cause duplicate debits
- [x] Every comp discount is linked to one OASIS TransactionId in the ledger; no discount without a debit
- [ ] The remaining daily limit caps the offer: from OASIS when provided, else the per-property limit (D-48).
      The per-property limit is done and tested (D-54); the limit OASIS provides waits for O-02.

## Superseded: tender flow (history, do not build)
Replaced by D-38 on 16 Dec 2026: the Tender API does not support card swipe (D-02).

### Toast message sequence
Same as UC-02, with these differences:
| # | Toast message | Difference for comps |
|---|---|---|
| 2 | TENDER_SEARCH | "Available" = comp AccountAvailability in $ |
| 4 | TENDER_RETRIEVE_PAYMENTS | Requested amount must be ≤ eligible − other player tenders, ≤ comp balance and ≤ remaining daily limit if known; never capped (D-24, until O-18); `type` per O-25; `tipAmount = 0` |
| 5 | TENDER_REDEEM | Any `tipAmount` is ignored (D-12) |
| 6 | TENDER_GRATUITY | **Always rejected**: ERROR_UNABLE_TO_PROCESS_REASON "Comps cannot pay tips" |

### Main flow – TENDER_REDEEM
1. Steps 1–6 of UC-02 (incl. replay, per-check lock and PIN re-check) using comp eligibility and comp balance
   (amounts in $, no conversion).
2. **Daily limit pre-check** if OASIS exposes it (AccountLimitBalance / RunningTotal, O-02); skipped safely otherwise.
3. Ledger PENDING with ExternalTransactionId and allocation.
4. `POST PlayerInfo/{playerId}/Transactions?isidempotent=true` (O-39) on the Comp account; Comment and audit user as in UC-02.
5. 201 / 200 → ledger POSTED; store response; ACCEPT. Crash and lost-response handling as UC-02 step 11 (D-27, D-29).

### Alternate flows
- **A1 Over daily limit** → nConnect answers "patron is over limit" → ERROR_UNABLE_TO_PROCESS_REASON
  with staff message (D-06), e.g., "Daily comp limit reached – remaining $12.00" when the remaining amount is known.
- **A2 Insufficient comp balance** (balance re-read from OASIS just before posting, D-36) → ERROR_INSUFFICIENT_FUNDS
  with the available amount; nothing posted.
- **A3 TENDER_GRATUITY on comps** → always rejected (D-12).
- **A4 Nothing comp-eligible / amount above eligible** → ERROR_UNABLE_TO_PROCESS_REASON with reason and eligible amount (D-24).
- **A5 nConnect timeout / Toast resend** → same as UC-02 A4 / A5.
- **A6 Alcohol** → apply the property's jurisdiction rule (O-17).

### Field mapping
As UC-02, except: Comp account instead of Point account; Amount in $ (no conversion);
"Available" = comp AccountAvailability; tip amount always 0.
