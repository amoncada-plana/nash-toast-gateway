# UC-01 Player lookup, balance inquiry and validation

| Field | Value |
|---|---|
| Status | In scope – must have |
| Phase | 1 |
| Toast API | Loyalty API 1.1.0 (`POST /toast/loyalty`) |
| Decisions | D-01, D-02, D-03, D-08, D-09, D-11, D-19, D-20, D-22, D-23, D-30, D-32, D-37, D-38, D-39, D-40, D-41, D-42 |
| Open items | O-04, O-15, O-33, O-37, O-43, O-46, O-50, O-51, O-52, O-53 (closed: O-07 → D-19, O-11 → D-11, O-14 → D-20, O-16 → D-33, O-23 and O-24 → D-22, O-28 → D-34, O-38 by V-11, O-41 → D-37, O-44 by V-14, O-48 → D-38) |
| Build status | Loyalty part built 15 Dec 2026, tested on simulators only (no Toast or nConnect sandbox run yet). Offers and posting (D-38) are built with UC-02 to UC-04 |

> **Loyalty API only (D-38, accepted 16 Dec 2026).** The Tender API does not support card swipe (D-02), so
> TENDER_SEARCH_CONFIG and TENDER_SEARCH are not used.

## Goal
Staff identify a casino player at the POS and see their points (with dollar equivalent) and comp dollars
without charging anything ("How much do I have?"). The same identification is reused to pay with points or comps
(UC-02, UC-03) so staff do not identify the player twice.

## Actors
- **Primary:** F&B staff (cashier, server) – staff-facing only; players see balances in the mobile app
- **Systems:** Toast POS, gateway, OASIS via nConnect

## Trigger
Staff tap **Rewards › Look Up Customer** and swipe the player card, or key in the account number where
the property allows it. Toast sends the lookup again during payment (T-45).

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
| `/toast/loyalty` | LOYALTY_REDEEM, LOYALTY_ACCRUE, LOYALTY_REVERSE | ACCEPT without posting (ACCRUE retries arrive with a new GUID); any submitted redemption goes in `rejectedRedemptions` (D-39). Current build; REDEEM and REVERSE will post (D-38), see below |
| `/toast/loyalty` | LOYALTY_SIGNUP | Declined with ERROR_ACCOUNT_INVALID (enrollment at the Players Club, D-20) |
| `/toast/loyalty` | LOYALTY_TRANSFER | Declined: HTTP 400 + `ERROR_INVALID_TOAST_TRANSACTION_TYPE` (D-22) |

## Main flow – LOYALTY_INQUIRE
1. Middleware validates API key, restaurant and payload; sets correlation ID = Toast-Transaction-GUID.
2. Route to the property by Toast-Restaurant-External-ID (unknown → ERROR_INVALID_RESTAURANT).
3. Resolve the identifier in this order:
   1. Known player token from a previous lookup → `GET PlayerInfo/{id}`
   2. Swipe data → `GET PlayerInfo?$search=CardSwipe=` (works with the card number as digits, V-6; Toast `swipeData` format O-15)
   3. Keyed number, only if the property allows it and step 2 found nobody → `GET PlayerInfo?$search=IdPrintedOnCard=`
      (Toast does not say whether the value was swiped or typed, O-50)
4. Read profile and balances in one call: `GET PlayerInfo/{id}?$select=accounts` (verified, V-11). The search
   response holds only `PlayerID` and a partial profile, no accounts, cards or stops (V-6), so this call, stops
   (`…/PlayerStop`) and cards (`…/Card`, V-8) are made in parallel after the search (O-08). If one of them fails, the
   lookup fails: no check is skipped. The card checks use the card whose `Track1` matches the swiped value.
5. Run player validation (below).
6. Convert points to dollars with PointsPerDollar (cached from `propertyinfo/Setting/PtsPerDollar`; setting name found by V-14, O-37).
7. Return `accountInfo` (opaque identifier, preferred name), `pointsBalance` (formatted string), a summary text
   (e.g., `Comp $45.00 · Points 12,500 (≈ $125.00)`), `offers = []`, `redemptionLimit.maxRedemptions = 0`
   (0 = no offers; null would mean unlimited, D-32). Current build; offers are added with UC-02 / UC-03.
8. Toast shows the balances and attaches the player to the check (appliedLoyaltyInfo).

## Behavior under D-38 (to be built with UC-02 to UC-04)
Replaces today's "ACCEPT without posting".

| Transaction type | Behavior |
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
| Player barred | PlayerStop exists | Reject with reason (any stop, O-53) |
| Card lost | IdLost = true | Reject with reason. From `PlayerInfo/{playerId}/Card` (V-8); sent only when `true`, absent = `false` (D-37) |
| Card inactive / expired | IdActive = false / expiry | Reject with reason. From `PlayerInfo/{playerId}/Card` (V-8; `IdActive` returned, `IdExpiry` absent) |
| Account frozen | AccountFrozen, or AccountFrozenDate set (O-53), on points or comps | Reject with reason (D-09) |
| Merged player | HTTP 301 | Switch to surviving PlayerID (no blind redirect). Until the 301 format is known (O-04), answered as "system unavailable" |
| Exclusions DAP / Self / Casino | — | **Not checked** for F&B (D-09) |
| PinProtected | PinProtected (profile, card or account) | Reject: "PIN-protected account – please see the Players Club" (D-19). Sent only when `true`; absent = `false` (D-37) |

## Alternate flows
- **A1 Keyed number not allowed** for the property → the printed number is not searched, so the player is not found (A2).
  The gateway cannot tell staff to swipe: it does not know the value was typed (O-50), and loyalty shows no message (D-22).
- **A2 Player not found** → ERROR_ACCOUNT_INVALID with HTTP 404, for LOYALTY_SEARCH and LOYALTY_INQUIRE (T-24, T-53).
- **A3 PlayerPrivacy flag set** → identify the player but suppress balances in INQUIRE and SEARCH. `PlayerPrivacy` is sent
  only when `true` (D-37).
- **A4 nConnect timeout / circuit open** → HTTP 500 without a body, also at the 4.5 s cut-off, until Toast names a code (O-51).
- **A5 Toast closes the socket after 5 s and may resend** → replay-safe (D-23); lookups are stateless GETs and read fresh data (D-41).
- **A6 POS offline** → Toast sends nothing; no gateway action.

## Field mapping
| Toast field | nConnect / OASIS | Rule |
|---|---|---|
| header Toast-Restaurant-External-ID | Property, nConnect instance | Property routing |
| header Toast-Transaction-GUID | — | Correlation ID |
| checkTransactionInformation.loyaltyIdentifier | CardSwipe / IdPrintedOnCard / PlayerID | Identifier resolution |
| searchCriteria.firstName / lastName / phone / email | `$search=FirstName=` / `LastName=` / `Phone=` / `Email=` | LOYALTY_SEARCH |
| AccountInfo.identifier | PlayerId (wrapped in opaque token) | Never raw IDs or card data |
| AccountInfo.firstName / lastName | `PlayerProfile.PreferredName` or `FirstName`, `LastName1` (Swagger has no `LastName`; use of `LastName2` to be agreed) | Display name only |
| AccountInfo.pointsBalance | Point account AccountBalance | Formatted string, e.g., "12,500" |
| `userMessage` (summary text) | Comp AccountBalance (AccountAvailability is not returned, V-11); points ÷ PointsPerDollar | D-11; rounded down, negative shown as 0 |

## Business rules
- No PIN; card swipe is the control (D-08).
- Card swipe data is never stored, returned or logged.
- Lookup method and display format configurable per property (D-40).
- Promo dollars not shown in Phase 1; addable later via the `{Promo}` template placeholder (D-11).
- Inbound auth: bare static API key in `Authorization`; invalid → ERROR_INVALID_TOKEN (D-22, D-34).

## Acceptance criteria
Ticked = proven by automated tests on simulators; the rest needs the sandbox.

- [ ] Card swipe returns points, dollar equivalent and comp dollars; average ≤ 500 ms
- [ ] Keyed account number works only where the property flag allows it
- [x] LOYALTY_SEARCH by name, phone and email returns matching players
- [ ] Each validation case returns its documented error code (loyalty shows no staff message, O-24)
- [ ] Merged player resolves to the surviving player
- [ ] PlayerPrivacy hides balances in INQUIRE
- [x] ACCRUE never posts to OASIS; REDEEM and REVERSE do not post until UC-02 to UC-04 are built; SIGNUP and TRANSFER are declined
- [x] No swipe data, full names or full player IDs in logs
