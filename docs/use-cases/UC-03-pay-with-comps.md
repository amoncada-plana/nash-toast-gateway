# UC-03 Pay with comp dollars

| Field | Value |
|---|---|
| Status | In scope |
| Phase | 1 |
| Toast API | Tender API 0.1.0 (`POST /toast/tender`), alternate payment type "Player Comps" |
| Decisions | D-03, D-04, D-05, D-06, D-10, D-12, D-13, D-14, D-19, D-22, D-23, D-24, D-27, D-28, D-29, D-36, D-38 (proposed) |
| Open items | O-01, O-02, O-04, O-08, O-10, O-13, O-17, O-18, O-25, O-32, O-42, O-47, O-48 |

> **On hold – pending D-38.** The tender flow below cannot be used with card swipe (D-02). It is kept unchanged until
> ECL decides on D-38 (O-48). The proposed replacement is in "Alternative implementation (D-38, proposed)".

## Goal
Staff apply the player's comp dollars as the "Player Comps" tender to pay all or part of a check,
respecting the OASIS daily comp limit. Comps never pay tips.

## Actors
- **Primary:** F&B staff · **Systems:** Toast POS, gateway, OASIS via nConnect, PostgreSQL ledger

## Preconditions
- Player identified (UC-01) or identified in TENDER_SEARCH
- "Player Comps" alternate payment type configured in Toast with the **gratuity prompt turned off**
- Menu data synced with "Comp eligible" tags / menu groups
- Daily limit configured in OASIS: $500 The Nash, $300 Kentucky
- Comp TransactionType and CompLocId per revenue center configured (O-13)

## Toast message sequence
Same as UC-02, with these differences:
| # | Toast message | Difference for comps |
|---|---|---|
| 2 | TENDER_SEARCH | "Available" = comp AccountAvailability in $ |
| 4 | TENDER_RETRIEVE_PAYMENTS | Requested amount must be ≤ eligible − other player tenders, ≤ comp balance and ≤ remaining daily limit if known; never capped (D-24, until O-18); `type` per O-25; `tipAmount = 0` |
| 5 | TENDER_REDEEM | Any `tipAmount` is ignored (D-12) |
| 6 | TENDER_GRATUITY | **Always rejected**: ERROR_UNABLE_TO_PROCESS_REASON "Comps cannot pay tips" |

## Main flow – TENDER_REDEEM
1. Steps 1–6 of UC-02 (incl. replay, per-check lock and PIN re-check) using comp eligibility and comp balance
   (amounts in $, no conversion).
2. **Daily limit pre-check** if OASIS exposes it (AccountLimitBalance / RunningTotal, O-02); skipped safely otherwise.
3. Ledger PENDING with ExternalTransactionId and allocation.
4. `POST PlayerInfo/{playerId}/Transactions?isidempotent=true` (O-39) on the Comp account; Comment and audit user as in UC-02.
5. 201 / 200 → ledger POSTED; store response; ACCEPT. Crash and lost-response handling as UC-02 step 11 (D-27, D-29).

## Alternate flows
- **A1 Over daily limit** → nConnect answers "patron is over limit" → ERROR_UNABLE_TO_PROCESS_REASON
  with staff message (D-06), e.g., "Daily comp limit reached – remaining $12.00" when the remaining amount is known.
- **A2 Insufficient comp balance** (balance re-read from OASIS just before posting, D-36) → ERROR_INSUFFICIENT_FUNDS
  with the available amount; nothing posted.
- **A3 TENDER_GRATUITY on comps** → always rejected (D-12).
- **A4 Nothing comp-eligible / amount above eligible** → ERROR_UNABLE_TO_PROCESS_REASON with reason and eligible amount (D-24).
- **A5 nConnect timeout / Toast resend** → same as UC-02 A4 / A5.
- **A6 Alcohol** → apply the property's jurisdiction rule (O-17).

## Business rules
- OASIS is the enforcer of the daily limit; the gateway never treats its own value as the source of truth.
- Comps bank on the player account; expiration is managed in OASIS (no gateway logic).
- Tax paid by comps pending O-10.
- Comps never pay tips: TENDER_GRATUITY always rejected and REDEEM `tipAmount` ignored (D-12).
- Gaming day from OASIS (EndOfDay / TimeZone: settings `TimeRollover` and `Server.TimeZone`, V-14, O-37), not Toast businessDate.
- Mobile-app offers already arrive as comp balance; no OASIS offers / coupons handling.

## Field mapping
As UC-02, except: Comp account instead of Point account; Amount in $ (no conversion);
"Available" = comp AccountAvailability; tip amount always 0.

## Alternative implementation (D-38, proposed)
Not approved (O-48). Same flow as the UC-02 alternative (offer → check-level discount → LOYALTY_REDEEM debit), with
these differences for comps:

- **Offer amount** = lowest of the comp-eligible total, the comp balance and the **remaining daily comp limit**, less
  any points offer already applied to the same items. Amounts in $, no conversion.
- **Daily limit:** reading the remaining limit before posting is open (O-02), and so is whether OASIS enforces it on
  Withdraw `"5"` postings (O-42, high priority). Both matter more here because the limit caps the offer.
- **LOYALTY_REDEEM:** Withdraw `"5"` on the Comp account. An over-limit answer posts nothing and goes in
  `rejectedRedemptions`; the response is still ACCEPT.
- **Points and comps on one check:** two offers, two OASIS postings, each with its own ExternalTransactionId.
- **Tax and tips:** comps cannot pay tax (O-10) and never pay tips.

**Pending confirmation:** O-48, O-10, O-47 (ECL) and O-15 (Toast, partly answered), email of 15 Dec 2026; O-02 and O-42 (Aristocrat),
not part of that email.

## Acceptance criteria
- [ ] Whole and partial check payment with comps works
- [ ] Split with points, cash and card on one check works (e.g., $100 check: $25 comps, $10 points, $65 card)
- [ ] Over-limit response posts nothing and shows a clear staff message
- [ ] Any TENDER_GRATUITY on comps is rejected
- [ ] Only comp-eligible items can be paid
- [ ] Toast resend and nConnect timeout never cause duplicate debits
- [ ] Limit pre-check used when available, skipped safely when not
