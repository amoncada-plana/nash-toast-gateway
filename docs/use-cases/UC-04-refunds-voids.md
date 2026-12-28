# UC-04 Refunds and voids

| Field | Value |
|---|---|
| Status | In scope |
| Phase | 1 |
| Toast API | Loyalty API 1.1.0 LOYALTY_REVERSE; Orders webhook (`order_updated`); Orders API |
| Decisions | D-04, D-05, D-10, D-15, D-22, D-23, D-25, D-27, D-29, D-38 |
| Open items | O-01, O-04, O-09, O-13, O-19, O-26, O-27, O-29, O-49, O-54 (closed: O-48 → D-38; O-45 → D-46) |

> **Implementation: Toast Loyalty API (D-38, accepted 16 Dec 2026).** The earlier tender design is kept at the end as
> history only.

## Goal
When a check paid with points or comps is voided or fully refunded, the value goes back to the same player's OASIS
account – never as cash. Refunds Toast does not send as a reversal are to be caught by the safety net and the nightly
reconciliation.

## Scope boundary
- **Whole check only** (D-15): all points and comps redeemed on the check go back, each once only.
- Single-item and partial refunds are not supported.
- **Refund of only the card part of a mixed check** (e.g., $25 comps and $75 card): undecided, to be tested (O-54).

## Actors
- **Primary:** F&B staff / manager · **Secondary:** ECL Finance (review queue)
- **Systems:** Toast POS, gateway, Worker Service, OASIS via nConnect

## Main flow – LOYALTY_REVERSE (voided check)
Documented by Toast for a voided check or a voided item related to the redeem (T-48).

1. Replay check: Toast retries a failed REVERSE with the same Toast-Transaction-GUID; return the stored response (D-23).
2. Find the original transaction in the ledger by `transactionId`.
3. **Original is an ACCRUE → ACCEPT, nothing posted.** A voided check can reverse the accrue too, and a payment change
   (a tip added later) reverses only the accrue; a credit here would return value twice, or for a check still paid.
4. **Original is a REDEEM** → credit the redemptions listed in the request, or all of them if the list is absent. Each is
   credited whole and **only once per `appliedDiscountGuid`**, for the amount in the ledger (Toast's documented sample
   lists the same redemption twice).
5. Ledger credit entry PENDING with a **new** ExternalTransactionId → Deposit `"2"` on the same account, idempotent, with
   ReferenceTransactionId = original debit → credit POSTED, original REVERSED.
6. Unknown original → ERROR_TRANSACTION_DOES_NOT_EXIST. Already reversed → stored response.

A voided item arrives as the same message, so it would credit the whole redemption. To verify in the sandbox: whether
voiding one item sends LOYALTY_REVERSE when the discount is check-level.

## Full-check refund
Required by the SOW. **Toast's official docs do not cover refunds**, so the design is chosen after the sandbox test (O-49,
P0.C.3):

| Test result | Design |
|---|---|
| LOYALTY_REVERSE points to the REDEEM | The main flow covers it; no extra refund logic |
| It points only to the ACCRUE, or is not sent | The safety net below detects the full refund and credits OASIS |

In both cases a redemption is credited only once, so a reversal and the safety net never both return it. Also to test: a
check fully covered by points or comps, which may have no payment to refund.

## Refund safety net (intraday)
1. `POST /toast/webhooks/orders`: verify Toast-Signature (HMAC-SHA256 over body + timestamp, per-subscription
   secret; Base64 in Toast's sample; timestamp source per O-27); persist the event; return 2xx within 2 s;
   dedupe on event `guid`; process asynchronously; upsert by order GUID.
2. Toast retries only on timeout / 404 / 429 / 5xx, after 5 and 10 minutes, then never, so the Worker polls the
   Orders API as backup.
3. A fully refunded check with a points or comps discount and no matching reversal → auto-credit if within the
   property's safe limit, otherwise flag in the admin review queue. Detection to be designed after the O-49 test;
   discount ↔ ledger match key per O-26.
4. Orders data also fills the employee on ledger entries (D-10).

## Nightly reconciliation
Runs per property after closeout + buffer (e.g., 6:00 a.m. property time), re-checks D-1 and D-2,
re-runnable from the admin page without double-posting.

| Code | Category | Action |
|---|---|---|
| M | Matched in Toast, ledger and OASIS | None |
| E1 | OASIS debited, Toast discount missing / check voided | Auto-credit (highest priority) |
| E2 | Ledger PENDING, nothing in OASIS | Toast discount exists → manual review; none → close as FAILED |
| E3 | Full-check refund in Toast without OASIS credit | Auto-credit (detection: O-49) |
| E4 | Amount mismatch (rounding / conversion) | Manual above threshold (e.g., > $0.01) |
| E5 | OASIS posting not in the ledger | Manual review |
| E6 | Toast points / comps discount not in the ledger | Manual review + alert |
| E7 | Gaming date ≠ business date | Report only |

Auto-fix rules: only return value to the player (never debit automatically); enabled per property with a
maximum amount; deterministic external ID (e.g., "R" + original) with `isidempotent=true`; every action
logged. Decisions on E2, auto-credit limits, report format and recipients: O-19.

Reconciliation inputs: `GET /orders/v2/ordersBulk?businessDate=yyyymmdd` (pageSize ≤ 100; 5 req/s per client
per location, 20 req/s global, 10,000 per 15 min), the ledger, and
`GET .../Transactions/ExternalTransactions/{externalTransactionId}` per posting, plus an orphan scan of
the accounts touched that day (postings by the gateway service user; query per O-29).

## Alternate flows
- **A1 Credit times out** → look up by ExternalTransactionId before any retry.
- **A2 REVERSE arrives before the REDEEM finished** → error; reconciliation resolves it.
- **A3 Single-item or partial refund in Toast** → not supported, no credit (D-15); card part of a mixed check: O-54.
- **A4 Refund after closeout** → caught by the D-1 / D-2 look-back.

## Field mapping
| Toast field | nConnect / OASIS | Rule |
|---|---|---|
| `transactionId` of the original | Ledger → original TransactionId, AccountId | Lookup |
| `redemptions[]` (absent = all), `appliedDiscountGuid` | Credit Amount | From the ledger, once per redemption |
| header Toast-Transaction-GUID (reverse) | New ExternalTransactionId | ≤ 20 chars |
| — | ReferenceTransactionId | Original TransactionId |
| Check number, from the ledger | Comment | Audit text |
| Orders API discount ↔ redemption | Ledger key | Match key per O-26 |

## Acceptance criteria
- [ ] A voided check returns the exact points and comps to the same OASIS accounts
- [ ] A full-check refund returns the exact points and comps, once only (design per O-49)
- [ ] A reversal of an ACCRUE never posts to OASIS
- [ ] No refund is ever paid out as cash
- [ ] Repeated LOYALTY_REVERSE never double-credits
- [ ] Every credit references the original debit
- [ ] Webhook returns 2xx within 2 s and loses no event on restart
- [ ] Full-check refunds without a reversal are auto-credited (within limit) or appear in the review queue
- [ ] Reconciliation report per property and business date shows M and E1–E7 with totals
- [ ] A reconciliation re-run never posts twice

## Superseded: tender flow (history, do not build)
Replaced by D-38 on 16 Dec 2026.

### Main flow – TENDER_REVERSE
1. Middleware and idempotency check (same as UC-02). A resent reverse returns the stored response (D-23).
2. Find the original REDEEM / GRATUITY in the ledger via `transactionToUpdate`.
3. Unknown original → ERROR_TRANSACTION_DOES_NOT_EXIST.
4. Already reversed → return the stored reversal response.
5. Amount to return = `tenderPaymentsToRemove[].amount` (whole payment).
6. Ledger credit entry PENDING with a **new** ExternalTransactionId.
7. `POST PlayerInfo/{playerId}/Transactions?isidempotent=true` (O-39) with the refund TransactionType (O-13),
   same account, ReferenceTransactionId = original OASIS TransactionId.
8. Original marked REVERSED, credit POSTED; ACCEPT.

### Field mapping
| Toast field | nConnect / OASIS | Rule |
|---|---|---|
| reverseTransactionInformation.transactionToUpdate | Ledger → original TransactionId, AccountId | Lookup |
| tenderPaymentsToRemove[].identifier, amount | Credit Amount | Whole payment |
| paymentsToRemove[] | — | Match ledger payment |
| header Toast-Transaction-GUID (reverse) | New ExternalTransactionId | ≤ 20 chars |
| — | ReferenceTransactionId | Original TransactionId |
| checkInfo.displayNumber | Comment | Audit text |
| Orders API payment ↔ tender payment | Ledger key | Match key per O-26; `tenderTransactionGuid` is internal-only and not used (D-25) |
