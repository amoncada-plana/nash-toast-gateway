# UC-01 Player lookup, balance inquiry and validation

| Field | Value |
|---|---|
| Status | In scope – must have |
| Phase | 1 |
| Toast API | Loyalty API 1.1.0 (`POST /toast/loyalty`); Tender API 0.1.0 search (`POST /toast/tender`) |
| Decisions | D-01, D-02, D-03, D-08, D-09, D-11, D-19, D-20, D-22, D-23, D-30, D-32, D-37, D-38 (proposed) |
| Open items | O-04, O-15, O-16, O-23, O-24, O-28, O-37, O-43, O-46, O-48 (closed: O-07 → D-19, O-11 → D-11, O-14 → D-20, O-38 by V-11, O-41 → D-37, O-44 by V-14) |

> **D-38 proposed (15 Dec 2026, awaiting approval O-48).** The Tender API does not support card swipe (D-02), so the
> TENDER_SEARCH_CONFIG and TENDER_SEARCH parts of this use case are **On hold – pending D-38**. Lookup by
> LOYALTY_INQUIRE is not affected. See "Planned behavior under D-38".

## Goal
Staff identify a casino player at the POS and see their points (with dollar equivalent) and comp dollars
without charging anything ("How much do I have?"). The same identification is reused by the tender flow
(UC-02, UC-03) so staff do not identify the player twice.

## Actors
- **Primary:** F&B staff (cashier, server) – staff-facing only; players see balances in the mobile app
- **Systems:** Toast POS, gateway, OASIS via nConnect

## Trigger
Staff tap **Rewards › Look Up Customer** and swipe the player card, or key in the account number where
the property allows it. At payment time, staff select "Player Points" / "Player Comps" and swipe (TENDER_SEARCH;
on hold – pending D-38, card swipe is not supported there).

## Preconditions
- Toast-Restaurant-External-ID is on the allow-list and mapped to a property
- Valid static API key in the Authorization header
- nConnect token available (renewed in the background)
- Property policy flags loaded (keyed account number allowed or not)

## Toast messages handled
| Endpoint | Transaction type | Gateway behavior |
|---|---|---|
| `/toast/loyalty` | LOYALTY_INQUIRE | Main lookup by swipe, scan or keyed account number |
| `/toast/loyalty` | LOYALTY_SEARCH | Name / phone / email search → nConnect `$search=FirstName=` / `LastName=` / `Phone=` / `Email=` (verified V-11, O-38 closed; an unknown field returns every player, so only these names are used) (Toast only searches by these) |
| `/toast/loyalty` | LOYALTY_REDEEM, LOYALTY_ACCRUE, LOYALTY_REVERSE | ACCEPT without posting (ACCRUE retries arrive with a new GUID). REDEEM and REVERSE would post under D-38 (proposed), see below |
| `/toast/loyalty` | LOYALTY_SIGNUP | Declined with ERROR_ACCOUNT_INVALID (enrollment at the Players Club, D-20) |
| `/toast/loyalty` | LOYALTY_TRANSFER | Declined; documented response code per O-23 (not supported) |
| `/toast/tender` | TENDER_SEARCH_CONFIG | **On hold – pending D-38.** Return `searchTermNames[]` (key, value, tenderPropertyType, maxLength): "Player Card" (+ "Account Number" where allowed). Toast displays only the first four. |
| `/toast/tender` | TENDER_SEARCH | **On hold – pending D-38.** Resolve player from `swipeData` / `scanData` / `searchTerms`; return results with "Available" |

## Main flow – LOYALTY_INQUIRE
1. Middleware validates API key, restaurant and payload; sets correlation ID = Toast-Transaction-GUID.
2. Route to the property by Toast-Restaurant-External-ID (unknown → ERROR_INVALID_RESTAURANT).
3. Resolve the identifier in this order:
   1. Known player token from a previous lookup → `GET PlayerInfo/{id}`
   2. Swipe data → `GET PlayerInfo?$search=CardSwipe=` (works with the card number as digits, V-6; Toast `swipeData` format O-15)
   3. Keyed number, only if the property allows it → `GET PlayerInfo?$search=IdPrintedOnCard=` (O-38)
4. Read profile and accounts: `GET PlayerInfo/{id}?$select=accounts` (PDF; not in Swagger, not yet tried). The search
   response holds only `PlayerID` and a partial profile, no accounts, cards or stops (V-6), so balances
   (`PlayerInfo/{playerId}/Accounts`), stops (`…/PlayerStop`) and cards (`…/Card`, V-8) are separate calls, made in
   parallel after the search (O-08). The card checks use the card whose `Track1` matches the swiped value.
5. Run player validation (below).
6. Convert points to dollars with PointsPerDollar (cached from `propertyinfo/Setting/PtsPerDollar`; setting name found by V-14, O-37).
7. Return `accountInfo` (opaque identifier, preferred name), `pointsBalance` (formatted string), a summary text
   (e.g., `Comp $45.00 · Points 12,500 (≈ $12.50)`), `offers = []`, `redemptionLimit.maxRedemptions = 0`
   (0 = no offers; null would mean unlimited, D-32).
8. Toast shows the balances and attaches the player to the check (appliedLoyaltyInfo).

## Main flow – TENDER_SEARCH
> On hold – pending D-38.

1. Same middleware, routing, resolution and validation as above.
2. Tender kind from Toast-Alternate-Payment-Type-GUID decides which balance is "Available":
   points (in $) for "Player Points", comp dollars for "Player Comps".
3. Return `searchResults[]` with opaque `tenderIdentifier` and properties: Name, Tier (OASIS `PlayerProfile.RankName`; there is no "Tier" field, N-07), Available.

## Planned behavior under D-38 (proposed, not approved)
Replaces today's "ACCEPT without posting" only if O-48 is approved.

| Transaction type | Planned gateway behavior |
|---|---|
| LOYALTY_INQUIRE | Lookup as above, plus `offers[]` for points and comps (`selectionType` CHECK, `amount` set by the gateway; UC-02, UC-03). `redemptionLimit.maxRedemptions` can no longer be 0 (D-32). Toast sends INQUIRE again during payment, with the offers already applied in `redemptions`; offers that are no longer valid go in `rejectedRedemptions`. |
| LOYALTY_REDEEM | Debit OASIS (Withdraw `"5"`); always ACCEPT, failures in `rejectedRedemptions` (UC-02, UC-03) |
| LOYALTY_REVERSE | Credit OASIS (Deposit `"2"`) only if the original transaction is a REDEEM posted by the gateway; otherwise ACCEPT without posting (UC-04) |
| LOYALTY_ACCRUE | Unchanged: ACCEPT, never posted |

Toast confirmed (15 Dec 2026) that the swiped value is sent as `loyaltyIdentifier`. Pending: its format, raw track data or
digits only (O-15); Toast Developer Support says it is not documented, so it must be tested with a real card on a Toast
device, as must whether later requests carry our identifier or the swiped value. Until that is known, treat `loyaltyIdentifier` as card swipe data: never log, store or return it.

## Player validation
| Check | nConnect field | Result |
|---|---|---|
| Player inactive | PlayerActive = false | Reject with reason |
| Player barred | PlayerStop exists | Reject with reason |
| Card lost | IdLost = true | Reject with reason. From `PlayerInfo/{playerId}/Card` (V-8); sent only when `true`, absent = `false` (D-37) |
| Card inactive / expired | IdActive = false / expiry | Reject with reason. From `PlayerInfo/{playerId}/Card` (V-8; `IdActive` returned, `IdExpiry` absent) |
| Account frozen | AccountFrozen | Reject with reason (or hide that balance) |
| Merged player | HTTP 301 | Switch to surviving PlayerID (no blind redirect) |
| Exclusions DAP / Self / Casino | — | **Not checked** for F&B (D-09) |
| PinProtected | PinProtected (profile, card or account) | Reject: "PIN-protected account – please see the Players Club" (D-19). Sent only when `true`; absent = `false` (D-37) |

## Alternate flows
- **A1 Keyed number not allowed** for the property → reject: "Swipe the player card".
- **A2 Player not found** → ERROR_ACCOUNT_INVALID (HTTP 404 for LOYALTY_SEARCH, as Toast documents).
- **A3 PlayerPrivacy flag set** → identify the player but suppress balances in INQUIRE and SEARCH. `PlayerPrivacy` is sent
  only when `true` (D-37).
- **A4 nConnect timeout / circuit open** → error code from the documented set of each API (D-22):
  - Tender (TENDER_SEARCH): ERROR_UNABLE_TO_PROCESS_REASON with `errorMessage` "Players Club system unavailable".
  - Loyalty: a documented loyalty code only (the Loyalty API has no ERROR_UNABLE_TO_PROCESS*); exact code and
    whether staff see any message per O-24.
- **A5 Toast closes the socket after 5 s and may resend** → replay-safe (D-23); lookups are stateless GETs.
- **A6 POS offline** → Toast sends nothing; no gateway action.

## Field mapping
| Toast field | nConnect / OASIS | Rule |
|---|---|---|
| header Toast-Restaurant-External-ID | Property, nConnect instance | Property routing |
| header Toast-Transaction-GUID | — | Correlation ID |
| checkTransactionInformation.loyaltyIdentifier | CardSwipe / IdPrintedOnCard / PlayerID | Identifier resolution |
| searchCriteria.firstName / lastName / phone / email | `$search=FirstName=` / `LastName=` / `Phone=` / `Email=` | LOYALTY_SEARCH |
| searchTransactionInformation.swipeData / scanData / searchTerms | `$search=CardSwipe=` / `IdPrintedOnCard=` | TENDER_SEARCH |
| AccountInfo.identifier / tenderIdentifier | PlayerId (wrapped in opaque token) | Never raw IDs or card data |
| AccountInfo.firstName / lastName | `PlayerProfile.PreferredName` or `FirstName`, `LastName1` (Swagger has no `LastName`; use of `LastName2` to be agreed) | Display name only |
| AccountInfo.pointsBalance | Point account AccountBalance | Formatted string, e.g., "12,500" |
| Summary text | Comp AccountBalance / AccountAvailability; points ÷ PointsPerDollar | D-11 |
| properties "Available" | Comp availability or points in $ | Per tender kind |

## Business rules
- No PIN; card swipe is the control (D-08).
- Card swipe data is never stored, returned or logged.
- Lookup method and display format configurable per property.
- Promo dollars not shown in Phase 1; addable later via the `{Promo}` template placeholder (D-11).
- Inbound auth: bare static API key in `Authorization`; invalid → ERROR_INVALID_TOKEN (D-22; loyalty confirmation O-28).

## Acceptance criteria
- [ ] Card swipe returns points, dollar equivalent and comp dollars; average ≤ 500 ms
- [ ] Keyed account number works only where the property flag allows it
- [ ] LOYALTY_SEARCH by name, phone and email returns matching players
- [ ] Each validation case returns its documented error code; a staff message is shown where Toast displays one
      (tender `errorDetails.errorMessage`; loyalty per O-24)
- [ ] Merged player resolves to the surviving player
- [ ] PlayerPrivacy hides balances in INQUIRE and TENDER_SEARCH
- [ ] TENDER_SEARCH shows "Available" for the selected tender kind
- [ ] Loyalty REDEEM / ACCRUE / REVERSE never post to OASIS; SIGNUP and TRANSFER are declined
- [ ] No swipe data, full names or full player IDs in logs
