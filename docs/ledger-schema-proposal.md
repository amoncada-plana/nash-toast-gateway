# Database schema proposal – ledger and menu data

> **Status: APPROVED, 21 Dec 2026 (P1.2.1).** Part 1 is built as the `InitialLedger` migration on branch
> `feature/p1-2-ledger-schema`; Part 2 (menu data) will be a second migration.
> Decisions 1 and 2 (§6) were agreed on 17 Dec 2026 (D-43). The credit retry rule (§2.5) was approved on 22 Dec 2026 (D-44).
> Part 1 is needed for UC-02, UC-03 and UC-04. Part 2 is needed for item eligibility (D-13).

## 1. What it must guarantee
| Guarantee | How the schema helps |
|---|---|
| No double debit when Toast repeats a request (D-05) | Unique key on Toast transaction GUID + type |
| No double credit for a void or refund (D-15) | Only one live credit per debit, and a credit ID derived from the debit ID |
| No discount without a debit (D-38) | Every redemption has its own ledger entry, linked to the OASIS transaction |
| Nothing lost after a crash or timeout (D-27) | The entry is saved as PENDING **before** OASIS is called |
| Full trace for Finance | Every status change is kept in a history table |

## 2. Part 1 – Ledger

```
toast_transaction  1 ──── 0..n  ledger_entry  1 ──── 1..n  ledger_entry_history
(what Toast sent)               (debit / credit in OASIS)   (status changes)
                                      │
                                      └── a credit points to its original debit
```

### 2.1 `toast_transaction`: one row per Toast request
Stores REDEEM, REVERSE and ACCRUE. ACCRUE posts nothing, but it must be known: when Toast reverses an ACCRUE the gateway
answers ACCEPT, while an unknown transaction is an error (UC-04). Lookups are not stored (D-41).

| Column | Type | Notes |
|---|---|---|
| `id` | bigint, identity | Primary key |
| `toast_transaction_guid` | varchar(100) | Header value |
| `transaction_type` | varchar(40) | `LOYALTY_REDEEM`, `LOYALTY_REVERSE`, `LOYALTY_ACCRUE` |
| `property_id` | varchar(32) | e.g. `nash` |
| `restaurant_external_id` | varchar(100) | Outlet |
| `identifier_hash` | bytea, null | Keyed hash of `loyaltyIdentifier`, never the value (D-05) |
| `identifier_hash_key_id` | varchar(16), null | Which key made the hash, for key rotation |
| `provider_key`, `provider_player_id` | varchar(12), varchar(50), null | Player the identifier belongs to, to compare on a repeat (decision 1) |
| `order_guid`, `check_guid` | varchar(100), null | From the request |
| `check_number` | varchar(50), null | For the OASIS comment and for reports |
| `reversed_transaction_guid` | varchar(100), null | REVERSE only: the `transactionId` Toast sent |
| `status` | varchar(12) | `PROCESSING`, `COMPLETED` |
| `response_http_status` | smallint, null | Saved answer |
| `response_body` | text, null | Saved answer, returned unchanged on a repeat. Holds no names and no card data |
| `received_at`, `completed_at` | timestamptz | UTC |

- **Unique:** (`toast_transaction_guid`, `transaction_type`)
- **Index:** `check_guid`

### 2.2 `ledger_entry`: one row per debit or credit
A REDEEM with points and comps creates two entries, each with its own OASIS posting.

| Column | Type | Notes |
|---|---|---|
| `id` | bigint, identity | Primary key |
| `toast_transaction_id` | bigint, null | → `toast_transaction`. Null when the safety net or reconciliation creates the credit |
| `property_id` | varchar(32) | |
| `entry_type` | varchar(6) | `DEBIT`, `CREDIT` |
| `value_kind` | varchar(6) | `POINTS`, `COMPS` |
| `origin` | varchar(16) | `TOAST`, `SAFETY_NET`, `RECONCILIATION`, `MANUAL` |
| `status` | varchar(10) | See 2.4 |
| `status_reason` | varchar(50), null | e.g. `PIN_PROTECTED`, `INSUFFICIENT_BALANCE`, `OVER_LIMIT` |
| `provider_key` | varchar(12) | Player system, e.g. `NCONNECT` (D-18) |
| `provider_player_id` | varchar(50) | Needed to post and look up (decision 1) |
| `provider_account_id` | varchar(50), null | Point or Comp account |
| `idempotency_key` | varchar(20), null | `ExternalTransactionId` sent to nConnect. Null when rejected before posting |
| `provider_transaction_id` | varchar(50), null | OASIS TransactionId |
| `original_entry_id` | bigint, null | Credits only: the debit being returned |
| `offer_identifier` | varchar(100), null | Offer that was redeemed |
| `applied_discount_guid` | varchar(100), null | Discount on the Toast check (O-26) |
| `amount` | numeric(12,2) | Dollars, always positive |
| `points` | bigint, null | Points posted; POINTS only |
| `points_per_dollar` | integer, null | Rate used; POINTS only |
| `eligible_total` | numeric(12,2), null | Eligible amount of the check at that moment, to explain the offer |
| `needs_review` | boolean | e.g. negative balance after posting (D-36) |
| `employee_ref` | varchar(100), null | Filled later from the Orders API (D-10) |
| `toast_business_date`, `gaming_date` | date, null | For reconciliation |
| `created_at`, `posted_at`, `updated_at` | timestamptz | UTC |

- **Unique:** `idempotency_key` where the entry's status is not FAILED. A credit confirmed as not posted (FAILED) is
  retried with the same ID (§2.5)
- **Unique:** `original_entry_id` where the entry is a credit and its status is not FAILED. The database itself refuses a
  second credit for the same debit.
- **Checks:** `amount > 0`; a credit must have `original_entry_id`; POINTS must have `points` and `points_per_dollar`
- **Indexes:** PENDING entries (crash recovery), `needs_review` entries, (`property_id`, `gaming_date`)

### 2.3 `ledger_entry_history`: audit
One row per status change, only ever added.

| Column | Type |
|---|---|
| `id` | bigint, identity |
| `ledger_entry_id` | bigint → `ledger_entry` |
| `old_status`, `new_status` | varchar(10) |
| `reason` | varchar(50), null |
| `changed_by` | varchar(50): `API`, `SWEEPER`, `RECONCILIATION` or the admin user |
| `changed_at` | timestamptz |

### 2.4 Statuses
| Status | Meaning |
|---|---|
| `PENDING` | Saved; OASIS not confirmed yet |
| `POSTED` | Confirmed by OASIS |
| `REVERSED` | Debit whose credit is POSTED |
| `FAILED` | Confirmed that OASIS did **not** post it. An unknown result stays PENDING |
| `REJECTED` | Refused before calling OASIS |

### 2.5 OASIS transaction ID (`idempotency_key`, max 20 characters)
- **Debit:** `D` + 18 random characters (A–Z and 0–9 without look-alikes), 19 in total.
- **Credit:** `C` + the same 18 characters as its debit.

A void from Toast and a credit from the safety net would therefore send the **same** ID, and OASIS itself refuses the second
one (V-13). This replaces the "R + original" idea in UC-04, which could exceed 20 characters.

**Retry after FAILED (D-44):** a credit confirmed as not posted is retried as a new entry with the **same**
ID. If OASIS posted the first attempt after all, it answers "duplicate" instead of posting the value twice. An unknown result
stays PENDING and is not retried (D-46, which closed O-45). Not yet verified in the sandbox: that OASIS posts an ID it refused before, rather
than answering "duplicate".

## 3. Part 2 – Menu data for eligibility (D-13)

### 3.1 `menu_sync`: one row per restaurant
| Column | Type | Notes |
|---|---|---|
| `restaurant_external_id` | varchar(100) | Primary key |
| `property_id` | varchar(32) | |
| `toast_last_updated` | varchar(40), null | Value from Toast; the menu is read again only when it changes |
| `last_success_at` | timestamptz, null | **Null = never read, so no offers** |
| `last_attempt_at` | timestamptz, null | |
| `last_error` | varchar(50), null | Code only |

### 3.2 `menu_item`: one row per item and menu group
| Column | Type | Notes |
|---|---|---|
| `restaurant_external_id` | varchar(100) | Key |
| `item_guid`, `group_guid` | varchar(100) | Key. The same item can be in several groups |
| `name` | varchar(255) | For reports and support |
| `tags` | text[] | Tag names of the item, its group and the parent groups |

- **Primary key:** (`restaurant_external_id`, `item_guid`, `group_guid`)
- A sync replaces all rows of the restaurant in one database transaction, so a failed sync keeps the last good copy.
- The tag names ("Points eligible", "Comp eligible") are property settings, so ECL can choose other names.

### 3.3 How it is used
1. Menu never read → no offers.
2. No item of the property has the tag → the whole check counts.
3. At least one item has the tag → only tagged items count. An item not found in the copy does not count.

Points and comps are evaluated separately.

## 4. Example: $60 check, $25 comps, then voided
| Step | `toast_transaction` | `ledger_entry` |
|---|---|---|
| REDEEM arrives | `AAA` REDEEM, PROCESSING | Debit, COMPS, $25.00, PENDING, key `D7K2…` |
| OASIS confirms | `AAA` COMPLETED, answer saved | Debit POSTED, OASIS ID `900123` |
| Toast repeats `AAA` | No new row; saved answer returned | No change |
| Check voided | `BBB` REVERSE, COMPLETED | Credit, $25.00, POSTED, key `C7K2…`; debit becomes REVERSED |

## 5. Security
- Never stored: card swipe data, the raw loyalty identifier, player names, phone or email.
- The player ID is stored because OASIS needs it to post a credit. It is never written to logs.
- The API and Workers use a database user that cannot change tables. Migrations use a separate user.

## 6. Decisions
| # | Question | Answer |
|---|---|---|
| 1 | Store the OASIS player ID as it is, or encrypted? D-18 suggested a masked or opaque value, but a masked value cannot be used to return money later | **Agreed 17 Dec 2026: as it is**, protected by database permissions and never logged. The database stays on the property |
| 2 | Store how each discount was spread over the items? Earlier plans did | **Agreed 17 Dec 2026: no.** Discounts and returns are for the whole check (D-15); `eligible_total` explains the amount |
| 3 | How long is data kept (O-30)? | Open (O-30), not needed to start. Nothing is deleted until ECL answers |

## 7. Not included
Property settings (before UAT, D-40), webhook inbox, orders store, reconciliation results, revenue centers. Each comes with
its own task (P1.2.5 to P1.2.7).

## 8. To verify in the Toast sandbox
- That the `transactionId` of a REVERSE is the `Toast-Transaction-GUID` of the original request. The spec only says "Id of a
  previous transaction", and finding the original debit depends on it.
- The match between `applied_discount_guid` and the discount in the Orders API (O-26).
