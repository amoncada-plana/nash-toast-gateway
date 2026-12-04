# Spec traceability matrix

> Decision **D-21**: every Toast / nConnect header, field, enum, status code, timing and behavior used in code
> has a row here with its official source. No source → open item in `scope.md`, no code.
> A DTO, mapper, error mapping or handler task may start only when every item it uses has a **verified** row.

## 1. Spec baseline (Toast)
Specs are **not committed** (licence not confirmed). Re-download from the URL and compare the SHA-256 before
relying on a spec; if the hash changed, review the diff and update this file.

| Spec | Version | Doc page | OpenAPI file | Retrieved | SHA-256 |
|---|---|---|---|---|---|
| Toast Loyalty Integration API | 1.1.0 | https://doc.toasttab.com/openapi/loyalty/overview/ | https://doc.toasttab.com/toast-api-specifications/toast-integrations-loyalty-api.yaml | 2026-11-23 | `758a34fa6bd32fa583af4cccfb72778d96e349eebfbb876eeb290cae93a35ca2` |
| Toast Tender Integration API | 0.1.0 | https://doc.toasttab.com/openapi/tender/overview/ | https://doc.toasttab.com/toast-api-specifications/toast-tender-api.yaml | 2026-11-23 | `e23a829ad3a70a21c107acc3a7f9c8f765389282bce607e229e34af6e4d14965` |
| Toast Orders API | 2.19.2 | https://doc.toasttab.com/openapi/orders/overview/ | https://doc.toasttab.com/toast-api-specifications/toast-orders-api.yaml | 2026-11-23 | `b274a4abaf907e466a576206a5df1361c6546d098b790fe9b8f08f850317e0dc` |
| Menus API | 2.7.0 | https://doc.toasttab.com/openapi/menus/overview/ | https://doc.toasttab.com/toast-api-specifications/toast-menus-api.yaml | 2026-11-23 | `433916ba7c303807a9e1e3856d09c783ed3427e2a6d8616726acc73aa4b1c696` |
| Restaurants API | 1.0.0 | https://doc.toasttab.com/openapi/restaurants/overview/ | https://doc.toasttab.com/toast-api-specifications/toast-restaurants-api.yaml | 2026-11-23 | `cc0e007deac01ad602abb030522a777580bfa350e3891cac5fc452bb3e599d05` |
| Configuration API | 2.5.0 | https://doc.toasttab.com/openapi/configuration/overview/ | https://doc.toasttab.com/toast-api-specifications/toast-config-api.yaml | 2026-11-23 | `a232692e4a21af1afa591492dedb06d44ccf1fd063a9b090d0e7e343ad39b22a` |
| Toast authentication API | 1.0.0 | https://doc.toasttab.com/openapi/authentication/overview/ | https://doc.toasttab.com/toast-api-specifications/toast-authentication-api.yaml | 2026-11-23 | `9ed82f2cf419391823b6ddc787bb8da1c0098e988516ab6bfdbfdd9d9841a958` |
| Webhooks (Orders) | — | Developer guide only (no OpenAPI file) | — | — | — |

Download links were taken from each doc page's "Download OpenAPI specification" link; no URL was guessed.

## 2. Matrix – Toast
`DG` = `https://doc.toasttab.com/doc/devguide/`. Status: **Verified** = read in the official doc on the given
date and awaiting engineer sign-off when first used in code; **Open** = blocked by the named O-xx.

| # | Item | Dir | Source | Status / date | Used in |
|---|---|---|---|---|---|
| T-01 | Toast calls a partner-hosted endpoint (loyalty, tender) | In | Loyalty / Tender spec overview | Verified 2026-11-20 | Api |
| T-02 | Auth: static API key, bare value in `Authorization` (no "Bearer"), ≤ 255 chars, separate sandbox/prod keys | In | DG `apiAuthenticatingRequestsFromToastApiClients.html`; DG `apiLoyaltyIntegrationAuthentication.html` | Verified 2026-11-20 (loyalty: Open O-28; built behind `IInboundAuthenticator`, D-34) | Api middleware |
| T-03 | Invalid key → `ERROR_INVALID_TOKEN` | Out | Tender `TenderTransactionStatus`; DG `apiLoyaltyErrorHandling.html` | Verified 2026-11-20 | Api middleware |
| T-04 | Loyalty headers: `Authorization`, `Toast-Restaurant-External-ID`, `Toast-Transaction-GUID`, `Toast-Transaction-Type` | In | Loyalty spec, operation `yourEndpointNamePost` | Verified 2026-11-20 | Contracts.Toast |
| T-05 | Tender headers: the four above + `Toast-Alternate-Payment-Type-GUID` | In | Tender spec, `POST /yourendpointname` | Verified 2026-11-20 | Contracts.Toast |
| T-06 | Loyalty types: INQUIRE, SEARCH, SIGNUP, REDEEM, ACCRUE, REVERSE, TRANSFER | In | Loyalty spec, `Toast-Transaction-Type` enum | Verified 2026-11-20 | Dispatcher |
| T-07 | Tender types: SEARCH_CONFIG, SEARCH, RETRIEVE_DISCOUNTS, RETRIEVE_PAYMENTS, REDEEM, GRATUITY, REVERSE | In | Tender spec, `POST /yourendpointname` | Verified 2026-11-20 | Dispatcher |
| T-08 | HTTP: 200 = ACCEPT, 400 = error status, 500 = unexpected | Out | Tender `TenderTransactionStatus`; DG `apiLoyaltyErrorHandling.html` | Verified 2026-11-20 | Api |
| T-09 | Tender codes: ACCEPT, ERROR_INVALID_TOAST_TRANSACTION_TYPE, ERROR_INVALID_INPUT_PROPERTIES, ERROR_INVALID_TOKEN, ERROR_INVALID_RESTAURANT, ERROR_ACCOUNT_INVALID, ERROR_ACCOUNT_NO_POST, ERROR_CHECKED_OUT, ERROR_FOLIO_IN_USE, ERROR_INSUFFICIENT_FUNDS, ERROR_TRANSACTION_DOES_NOT_EXIST, ERROR_TRANSACTION_CANNOT_BE_REVERSED, ERROR_UNABLE_TO_PROCESS, ERROR_UNABLE_TO_PROCESS_REASON, ERROR_UNMAPPED_ITEMIZER, ERROR_UNMAPPED_SPECIFIC_ITEMIZER (ERROR_NETWORK, ERROR reserved for POS) | Out | Tender spec, schema `TenderTransactionStatus` | Verified 2026-11-20 | Error catalogue (D-22) |
| T-10 | Loyalty codes: ACCEPT, ERROR_INVALID_TOAST_TRANSACTION_TYPE, ERROR_ACCOUNT_INVALID, ERROR_INVALID_INPUT_PROPERTIES, ERROR_TRANSACTION_DOES_NOT_EXIST, ERROR_INVALID_TOKEN, ERROR_TRANSACTION_CANNOT_BE_REVERSED, ERROR_INVALID_RESTAURANT, ERROR_ALREADY_REGISTERED, ERROR | Out | DG `apiLoyaltyErrorHandling.html` | Verified 2026-11-20 | Error catalogue (D-22) |
| T-11 | Staff text: `ERROR_UNABLE_TO_PROCESS_REASON` + `errorDetails.errorMessage` (tender); loyalty custom messages generally not displayed | Out | Tender `TenderTransactionStatus`; DG `apiLoyaltyErrorHandling.html` | Verified 2026-11-20; loyalty `message` is logging only – Toast Developer Support, 24 Nov 2026 (O-24 closed by D-22). The page's `ERROR` description contradicts this: verify in sandbox (P1.14.5) | Error catalogue |
| T-12 | Latency 500 ms average, 5 s max; Toast "may close the socket and send another request" | In | DG `apiLoyaltyLatencyRequirements.html`; DG `apiTenderProviderIntegrationsOverview.html` | Verified 2026-11-20 | Deadline middleware, replay (D-23) |
| T-13 | Loyalty retries: REVERSE same GUID, ACCRUE new GUID, REDEEM not retried; partner returns cached response | In | DG `apiLoyaltyIntegrationNetworkFailureAndIdempotence.html` | Verified 2026-11-20 | Replay (D-23) |
| T-14 | `searchConfigResponse.searchTermNames[]` {key, value, tenderPropertyType, maxLength}; first four displayed | Out | Tender spec; DG `apiTenderPmsIntegration.html` | Verified 2026-11-20 | TENDER_SEARCH_CONFIG |
| T-15 | `searchTransactionInformation`: swipeData, scanData, searchTerms[], orderGuid, checkGuid, revenueCenterGuid | In | Tender spec | Verified 2026-11-20 | TENDER_SEARCH |
| T-16 | `searchResults[]`: tenderIdentifier, properties, additionalProperties, expansionSearchCriteria, tenderCoupons; tenderIdentifier never from sensitive data | Out | Tender spec | Verified 2026-11-20 | TENDER_SEARCH, D-30 |
| T-17 | `paymentsResponse.tenderPayments[]`: name, identifier, type, amount, tipAmount, paymentGuid | Out | Tender spec | Verified 2026-11-20 (`type` values: Open O-25) | RETRIEVE_PAYMENTS |
| T-18 | Amount lower than requested on RETRIEVE_PAYMENTS | Out | Not documented | Open O-18 (D-24 applies) | RETRIEVE_PAYMENTS |
| T-19 | Ignore non-zero `tipAmount` on REDEEM; use TENDER_GRATUITY to consume tips | In | DG `apiTenderPmsIntegration.html` | Verified 2026-11-20 | REDEEM, GRATUITY (D-12) |
| T-20 | `reverseTransactionInformation`: transactionToUpdate, paymentsToRemove, tenderPaymentsToRemove, discountsToRemove, tenderDiscountsToRemove, tenderCouponsToRemove, checkInfo, originalTransactionStatus, orderGuid | In | Tender spec; DG `apiTenderPmsIntegration.html` | Verified 2026-11-20 | TENDER_REVERSE |
| T-21 | REVERSE triggers: voided payment, voided order, discount timeout; only REDEEM and GRATUITY reversible | In | DG `apiTenderPmsIntegration.html`; `TenderTransactionStatus` | Verified 2026-11-20 | TENDER_REVERSE |
| T-22 | `AccountInfo`: identifier, firstName, lastName, phone, email, pointsBalance (string, INQUIRE only) | Out | Loyalty spec, schema `AccountInfo` | Verified 2026-11-20 | LOYALTY_INQUIRE (D-32) |
| T-23 | `redemptionLimit.maxRedemptions`: null = unlimited, 0 = none, absent = no restriction | Out | DG `apiLoyaltyTransactionDescriptions.html` | Verified 2026-11-20 | LOYALTY_INQUIRE (D-32) |
| T-24 | LOYALTY_SEARCH: 404 + ERROR_ACCOUNT_INVALID when no accounts found | Out | DG `apiLoyaltyTransactionDescriptions.html` | Verified 2026-11-20 | LOYALTY_SEARCH |
| T-25 | LOYALTY_TRANSFER (not supported) → HTTP 400 + `ERROR_INVALID_TOAST_TRANSACTION_TYPE` | Out | DG `apiLoyaltyErrorHandling.html`; Toast Developer Support confirmation, 24 Nov 2026 | Verified 2026-11-24 (O-23 closed by D-22) | Dispatcher |
| T-26 | No loyalty/tender calls offline (~40 s to offline mode); accruals sent after reconnect | In | DG `apiLoyaltyProgramIntegrationOverview.html`; platform guide `platformOfflinePaymentsOverview.html` | Verified 2026-11-20 | UC-01 A6 |
| T-27 | Tender API not usable for Orders API / Online Ordering checks or contactless payments | In | DG `apiTenderProviderIntegrationsOverview.html` | Verified 2026-11-20 | UC-02 A8 |
| T-28 | Endpoint: HTTPS, TLS 1.2+, must not return 3xx, accept all Toast source IPs | In | DG `apiEndpointRequirements.html` | Verified 2026-11-20 | Hosting (D-31) |
| T-29 | Toast source IPs: 9 production, 4 sandbox (same list for webhooks) | In | DG `apiSourceIpAddresses.html` | Verified 2026-11-20 | WAF allow-list |
| T-30 | Webhook signature: HMAC-SHA256 over body + timestamp, per-subscription secret, Base64 in sample | In | DG `apiMessageSigning.html` | Verified 2026-11-20 (timestamp source: Open O-27) | Webhook endpoint |
| T-31 | Webhook: 2xx within 2 s; retries on timeout/404/429/5xx after 5 and 10 min, then never | In | DG `apiTimeouts.html`; DG `apiRetrySupport.html` | Verified 2026-11-20 | Webhook endpoint |
| T-32 | Webhook headers: Toast-Attempt-Number, Toast-Event-Type, Toast-Event-Category, Toast-Restaurant-External-ID; dedupe on event `guid`; events `order_updated`, `channel_order_updated` | In | DG `devOrdersWebhookRef.html` | Verified 2026-11-20 | Webhook inbox |
| T-33 | ordersBulk: `businessDate=yyyymmdd`, `pageSize` ≤ 100, `page` | Out | Orders spec, operation `ordersBulkGet` | Verified 2026-11-20 | Polling, reconciliation |
| T-34 | Rate limits: 5 req/s per client per location, 20 req/s global, 10,000 per 15 min | Out | DG `apiRateLimiting.html` | Verified 2026-11-20 | Toast API client |
| T-35 | `Payment.refundStatus` NONE/PARTIAL/FULL; `refund` {refundAmount, tipRefundAmount, refundDate, refundBusinessDate, refundTransaction} | In | Orders spec, schema `Payment` | Verified 2026-11-20 | Safety net |
| T-36 | `Payment.tenderTransactionGuid` is "for internal use only" – not used | — | Orders spec, schema `Payment` | Verified 2026-11-20 (match key: Open O-26) | D-25 |
| T-37 | Restaurants `general.timeZone` (IANA), `closeoutHour` 0–12 | In | DG `apiRestaurantInformation.html` | Verified 2026-11-20 | Gaming-day conversion |
| T-38 | Menus V2 `itemTags` | In | DG `apiMappingMenusApiValuesToOtherToastApisAndTheMenuDataExport_V2.html` | Verified 2026-11-20 | Eligibility (D-13) |
| T-39 | TENDER_RETRIEVE_DISCOUNTS is a tender type (request carries `discountsTransactionInformation`, response `discountsResponse`); REDEEM consumes discounts "previously retrieved with TENDER_RETRIEVE_DISCOUNTS". Gateway offers no discounts and answers ACCEPT with an empty `discountsResponse`. | In/Out | Tender spec 0.1.0 (`Toast-Transaction-Type` enum; request/response descriptions; `RedeemTransactionInformation`) | Verified 2026-11-23 | RETRIEVE_DISCOUNTS stub (UC-02 row 3, P1.8.1) |
| T-40 | Whether Toast always sends TENDER_RETRIEVE_DISCOUNTS for our alternate payment types | In | Not documented | **Verify in sandbox (P0.C.3):** log whether it arrives; if never sent, drop the stub | Spike, P1.8.1 |

## 3. Matrix – nConnect (API v1.8.4021, internal PDF – never commit it)
Page pass P0.S.3 done 24 Nov 2026 (text extraction of the local PDF; footer page numbers = PDF page index).
Only what the PDF states is recorded. **Documented** = the call/field exists on that page; a row is codeable only
when every part it needs is documented (JSON shape included). Gaps are open items in `scope.md`.
Swagger cross-check of every row (2 Dec 2026): §4.

| # | Item | Page(s) | Status | Used in |
|---|---|---|---|---|
| N-01 | `POST api/vX/PlayerInfo/{PlayerID}/Transactions?isidempotent=true` for debits/credits; account-level variant `…/Accounts/{accountId}/Transactions?isidempotent=true` also exists (p. 120) | 119–120 (pp. 164–167 cited earlier show PlayerRedemption pages: recheck) | Verified (D-04) | Value posting |
| N-02 | Idempotency: PlayerID + account + ExternalTransactionId (≤ 20 chars); 201 new, 200 duplicate | 105, 119–120, 172 | Verified (D-05). Conflict: p. 105 search table calls it an "integer value"; p. 172 dataset says string maxLen 20 → treat as string ≤ 20 | Value posting |
| N-03 | Token lifetime design (~60 s, no refresh token); sample `expires_in: 59`, `refresh_token: null` | 17 | Verified (D-07); real `expires_in` Open O-03 | Token provider |
| N-04 | Token: `POST` to the Authorization Endpoint given at registration; header `Authorization: Basic base64(clientId:clientSecret)`; form `grant_type=password&username=…&password=…&scope=<Realm>`; response `access_token`, `token_type`, `expires_in`, `refresh_token`; API calls send `Authorization: Bearer <token>` and `Content-Type: application/json` | 17 | **Verified 2026-11-24.** Endpoint path and Realm value are per-client registration data (O-35) | `Adapters.NConnect/Auth` (P0.C.2) |
| N-05 | Base URL `http[s]://<domain>/api/vX/` (vX = API version, e.g. `v2`); resources PlayerInfo, PropertyInfo, ClientInfo, Storage, Utility, Bonusing, Marketing; JSON in/out | 15, 16, 19 | Documented. Host and version for each environment: Open O-35 | Client options |
| N-06 | `GET api/vX/PlayerInfo?$search=<Property>=<value>`; properties include `CardSwipe`, `IDPrintedOnCard` (p. 97) / `IdPrintedOnCard` (p. 99), FirstName, LastName, Email, Phone (10 digits), combined with commas; `$top`/`$skip`, default top 100 | 18–19, 97–99 | Documented. CardSwipe input format Open O-15; JSON response shape Open O-34 | Player lookup |
| N-07 | `GET api/vX/PlayerInfo/{PlayerID}` and `?$select=accounts`; PlayerProfile `Preferred Name` (32), `Player Rank` (32), `Rank Name` (64, e.g. Gold). **No "Tier" field**: tier = `Rank Name` | 98, 100, 149–150, 159–163 | Documented. JSON spelling of space-named fields and response shape Open O-34 | Player lookup |
| N-08 | Flags: PlayerProfile `PlayerActive`, `PlayerPrivacy`, `PinProtected`; PlayerCard `IdActive`, `IdExpiry` (gaming date), `IdLost`, `PinProtected`; PlayerBalance `AccountFrozen`; PlayerAccounts `AccountActiveField`, `PinProtected`; playerStop `StopActive`, `StopAction`, `StopType` (`GET …/PlayerInfo/{PlayerID}/PlayerStop`, 404 if none) | 49, 101, 117, 134–136, 140–142, 161, 168 | Documented. JSON shape Open O-34 | Validation, D-19 |
| N-09 | PlayerBalance `AccountBalance` (decimal), `AccountAvailability` (long), `AccountId`, `AccountFrozen`; PlayerAccounts `AccountType` (int); `GET …/PlayerInfo/{playerID}/Accounts[/AccountsType/{id}\|/{accountId}]`; `GET api/vX/PropertyInfo/AccountTypes` (Point, Cash, PROMO, Comp) | 20, 104, 134–135, 140–141 | Documented. Point / Comp AccountType codes Open O-36 | Balances |
| N-10 | AccountLimitBalance `LimitId`, `RunningTotal`, `ExpiresOn`; propertyTransactionLimit / RankLimit datasets; `PropertyInfo/PropertyTransaction` (limit definitions) | 22, 46, 89–92, 131 | **No endpoint returns a player's remaining limit**; Open O-02 | UC-03 pre-check |
| N-11 | `GET api/vX/PropertyInfo/Setting` "PointsPerDollar setting" (p. 31; p. 22 lists `Settings`); propertySettings `SettingName`, `SettingValue`; PropertyProfile `TimeZone`, `EndOfDay` via `PropertyInfo/Profile` or `GET api/vX/PropertyInfo` | 20–22, 31, 79–80, 86 | Documented. PointsPerDollar field/setting name and path spelling Open O-37 | Rules engine (D-33), gaming day |
| N-12 | Transactions dataset: `AccountId` (32, req.), `TransactionType` (int, req.), `ExternalTransactionId` (≤ 20, req.), `Amount` (decimal, req.), `Comment` (≤ 1024, **req.**), `Reference Transaction Id`, `UserId`, `LocationId`, `AccountType` (string, req.), `GamingDate`, … Audit user comes from the token. **`CompLocId` is not a Transactions field** | 19, 119–120, 172–174 | Documented. TransactionType codes and Amount sign Open O-13; JSON spelling and response body Open O-34 | Value posting |
| N-13 | `GET api/vX/PlayerInfo/{PlayerID}/Accounts/{accountId}/Transactions/ExternalTransactions/{externalTransactionId}` (needs **account ID**: ledger must store it); alt. `…/Transactions?$Search=Exttransactionid=` | 105 | Documented. Response body and 404 meaning Open O-34 | FindPosting |
| N-14 | 301 returned when searching a merged player; merged list `GET api/vX/PlayerInfo/PlayerLink/Merged?$filter=MergeDate gt '<date>'` | 18, 98, 117 | Documented. Location header / body format Open O-04 | Player lookup |
| N-15 | Generic statuses only: 201, 400, 404, 500 (p. 18 omits 200 and 301, used elsewhere) | 18 | No error body or business codes documented; Open O-04 | Error mapping |
| N-16 | No rate / concurrency limits documented. Transactions listable only per player + account (`…/Transactions?$Search=startDatetime=…,endDatetime=…`); default top 100 | 16, 97, 104–105 | Open O-29 (no property-wide daily listing) | Resilience, reconciliation |

## 4. nConnect Swagger cross-check (sandbox definition)
Source **S** = `docs/nconnect/swagger/swagger-docs-v1.json`, exported 2 Dec 2026 from
`https://3p-wallet-svc3.dev.local:50143/ATI.nConnectOasis/swagger/docs/v1` (Swagger 2.0, `info`: ATI.Oasis.Web.API v1,
276 paths, 260 definitions). SHA-256 `7c2e0b76b7d8ce92c6de2213d68d1f01f5aabd3eb42e6fc4892ba6151cad8f5c`.
Summary in `docs/nconnect/README.md`.

Rules for using S:
- S is generated from the sandbox server (Swashbuckle), so it is the authority for **paths, field names and field types**
  of that deployment. The PDF stays the authority for **behavior** S does not describe (auth, idempotency, status codes).
- Where S and the PDF disagree, neither is picked: the conflict is an open item.
- S documents only `200`/`204`, no error model, no auth scheme, and shows OData options as a body parameter (a
  Swashbuckle artefact of `ODataQueryOptions`, OData v3 `System.Web.Http.OData`; listed options: Filter, OrderBy, Top,
  Skip, Select, Expand, InlineCount, Format, SkipToken).

Model names below are short for `nConnect.Resources.PlayerInfo.Entities.*` (player) and
`ATI.Oasis.Web.API.PropertyInfo.Entities.*` (property).

| # | What S shows | Effect |
|---|---|---|
| N-01 | `POST /api/v1/PlayerInfo/{playerId}/Transactions` body `Transaction` (single) and `…/Accounts/{accountId}/Transactions`; `/api/v2/…` variants take `Array[Transaction]`. Response `200 System.Object` (shape not documented). Optional headers `UserId`, `ApplicationId`, `AreaId`, `GamingDate` (mm/DD/yyyy, with `Shift`), `LocationId` (defaults to the token's ClientId), `Shift`. | Path confirmed, `{playerId}` spelling. Response body: O-34 |
| N-02 | **No `isidempotent` parameter** anywhere in S; only `200` listed (PDF: 201 new / 200 duplicate). | Conflict PDF ↔ S: **O-39** |
| N-03, N-04 | No `securityDefinitions`, no token endpoint. Every protected call takes header `Authorization: Bearer [accesstoken]`. `PUT /api/v1/configuration/tokencredentials` returns `TokenInformation` {Token, nCompassToken}: not the documented flow, not used. | Token stays per PDF p. 17 (O-03, O-35) |
| N-05 | Base `https://3p-wallet-svc3.dev.local:50143/ATI.nConnectOasis`, version **v1** (PDF examples use v2; S has v2 only for bulk transaction POST). Resource paths: `PlayerInfo` (PascalCase), `propertyinfo` (lowercase). | Sandbox base confirmed (O-35) |
| N-06 | `GET /api/v1/PlayerInfo` → `PageResult[PlayerInfo]` {Items, NextPageLink, Count}. **`$search` and the fields CardSwipe / IdPrintedOnCard do not appear in S**; OData v3 has no `$search`. Card lookup by number exists only under a known player (`PlayerInfo/{playerId}/Card/{cardNumber}`). `PlayerCard` has IdNumber, IdEncoding, IdReaderType, Track1–3. | Conflict PDF ↔ S: **O-38**; swipe format O-15 |
| N-07 | `GET /api/v1/PlayerInfo/{playerId}` → `PlayerInfo` {PlayerID, PlayerProfile, Cards, PlayerAccountBalance, Stop, Link, PinInfo, ErrorCode, ErrorText, …}. `PlayerProfile` fields `FirstName`, `MiddleName`, **`LastName1`, `LastName2`** (no `LastName`), `PreferredName`, `FullName`, `PlayerRank`, **`RankName`** (no spaces). `$select` not shown as a parameter. | JSON spelling answered (O-34 part) |
| N-08 | `PlayerProfile.PlayerActive`, `PlayerPrivacy`, `PinProtected`; `PlayerCard.IdActive`, `IdExpiry`, `IdLost`, `PinProtected`; `PlayerAccount.AccountActiveField`, `PinProtected`; `PlayerBalance.AccountFrozen`; `PinInfo` {IsPinSet, BadPinCount, IsPinLocked}. `GET /api/v1/PlayerInfo/{playerId}/PlayerStop` → `Array[PlayerStop]` {StopType, StopAction, StopActive} (S: 200 only; PDF: 404 if none). | Field names and types answered |
| N-09 | `GET /api/v1/PlayerInfo/{playerId}/Accounts` → `Array[PlayerAccountBalance]` {PlayerAccount[], PlayerBalance[]}. `PlayerAccount` {AccountId, AccountName, **AccountType string**, PinProtected, CreditType int enum 0–3, AccountActiveField, …}. `PlayerBalance` {AccountId, CompLocId, CompItemId, AccountFrozen, **AccountBalance double**, **AccountAvailability int64**, AccountLimitBalances[]}. Also `…/Accounts/{accountId}` and `…/Accounts/AccountType/{accountTypeId}` (singular). **No `PropertyInfo/AccountTypes`**; account types with their transaction types: `GET /api/v1/propertyinfo/Accounts` → `Array[PropertyAccount]` {AccountName, AccountType, CreditType, AccountActive, AllowNegative, PinProtected, Transactions[PropertyTransactionType]}. | Shapes answered; codes answered for the sandbox by V-5 (Points `"1"`, Comps `"2"`; O-36 closed). Meaning of CreditType values not documented |
| N-10 | `PlayerBalance.AccountLimitBalances` → `AccountLimitBalance` {LimitId int32, RunningTotal double, ExpiresOn, CheckSum}, so **the Accounts call does return running totals**. Limit amounts: `GET /api/v1/propertyinfo/ClubRanks` → `PropertyClubRank` {RankId, RankName, RankLimits[`RankLimit` {RankLimitId, AccountType int32, TransactionType int32, Amount double, IsDailyLimit, IsMinLimit}]}. How `LimitId` relates to `RankLimitId` is not documented. No `PropertyInfo/PropertyTransaction`. | O-02 narrowed |
| N-11 | `GET /api/v1/propertyinfo/Setting` → `Array[PropertySetting]` {SettingID, SettingName, SettingValue (string), SettingValidation, SettingComment}; `GET …/propertyinfo/Setting/{settingName}`. **No `Settings` path.** `PointsPerDollar` appears in S only inside a bonusing model, not as a setting name. `GET /api/v1/propertyinfo/Profile` → `Array[PropertyProfile]` {TimeZone, …}: **no `EndOfDay` field**. No root `PropertyInfo` route. | Path answered (O-37 part); EndOfDay source: O-37 |
| N-12 | `Transaction` {AccountId, TransactionId, **TransactionType string**, ExternalTransactionId, **Amount double**, Balance double, Comment, CreateDateTime, UserId, MachineId, LocationId, ExpirationDate, **ReferenceTransactionId**, ShiftId, AccountName, **AccountType string**, GamingDate, …}. S has **no required list and no maxLength** (PDF: Comment ≤ 1024 required, ExternalTransactionId ≤ 20). Transaction types: `GET /api/v1/propertyinfo/TransactionType` → `PropertyTransactionType` {TransactionName, TransactionType string, TransactionDescription, TransactionTypeActive, TransactionEffect int enum 0–3}. `CompLocId` is on `PlayerBalance`, not `Transaction`; comp items: `GET /api/v1/Outlets/CompItems`, `/api/v1/propertyinfo/CompItems`. | JSON spelling answered; codes and sign O-13. Amount is a JSON double: map from `decimal` cents explicitly |
| N-13 | `GET /api/v1/PlayerInfo/{playerId}/Accounts/{accountId}/Transactions/ExternalTransactions/{externalTransactionId}` → `200 Array[Transaction]` (not-found behavior not documented). | Shape answered; not-found: O-34 |
| N-14 | No 301 response in S. No `PlayerLink/Merged`. `GET /api/v1/PlayerInfo/{playerId}/PlayerLink` → `Array[PlayerLink]` {LinkID, PlayerId, LinkType, LinkActive, MergeCreateDateTime}; link types `GET /api/v1/propertyinfo/PlayerLinkType`. | 301 format still O-04 |
| N-15 | Only `200` (413 operations) and `204` (2). No error model. Error-like fields: `PlayerInfo.ErrorCode`, `PlayerInfo.ErrorText` (string). | Still O-04 |
| N-16 | No rate limits. Transaction listing only per player (`GET /api/v1/PlayerInfo/{playerId}/Transactions`) or per player + account. | Still O-29 |
| — | Redemption flow exists in S: `POST /api/v1/PlayerInfo/{playerId}/Redemption` body `Redemption` {AccountType int32, TransactionType int32, RedemptionType, ItemId, Amount, AmountAsDollars, Issue/Settle/Void date-times and user IDs, Status, AutoSettled, …}; `GET /api/v1/PlayerInfo/Redemption` (all players); `GET /api/v1/propertyinfo/RedemptionTypes`. | Input for O-01 only; not used (D-04) |

## 5. nConnect calls verified in the sandbox
Manual calls (Hoppscotch, 2 Dec 2026, requests only, no responses captured; V-5 and V-6 on 3 Dec 2026 with the
response body). Details: `docs/nconnect/README.md` "Calls verified manually in the sandbox" (V-1…V-8).

| # | Verified | Rows affected | Still open |
|---|---|---|---|
| V-1 | Token: `POST https://3p-wallet-svc3.dev.local:50143/ATI.IdentityServer/issue/oauth2/token`, Basic client auth, password grant, `scope=urn:nC_realm` | N-04 path and flow confirmed for the sandbox; O-35 Realm answered for DEV / SANDBOX-QA | O-03 (`expires_in`), response body; form content type as sent by the gateway |
| V-2 | `GET …/api/v1/playerinfo?$search=IdPrintedOnCard=<value>` works | N-06: PDF `$search` syntax confirmed for `IdPrintedOnCard` despite Swagger (O-38 part) | Response shape (O-34), no-match result |
| V-3 | Exported "CardSwipe" request actually searched `IdPrintedOnCard` | — | Superseded by V-6 |
| V-4 | `GET …/api/v1/playerinfo/{playerId}/PlayerStop` works | N-08 path confirmed | 200 vs 404 when no stop; response shape |
| V-5 | `GET …/api/v1/propertyinfo/Accounts` returns a plain array of `PropertyAccount` in PascalCase; `AccountType` is a JSON string; Points = `"1"`, Comps = `"2"`, Promo = `"4"`; `AllowNegative: true` on Points and Comps. Body: `docs/nconnect/samples/propertyinfo-accounts.sandbox.json` | N-09 codes (O-36 closed for the sandbox); N-12 `AccountType string` confirmed on the wire; O-34 casing confirmed for this endpoint | Absent fields (`AccountActive`, `PinProtected`, `CreditType`, `Transactions`) → DTO fields optional; PROD codes; O-40 (negative balances); O-13 |
| V-6 | `GET …/api/v1/playerinfo?$search=CardSwipe=<value>` works and returns a `PageResult` with `Items` only; each item has `PlayerID` (string) and a partial `PlayerProfile` (names, `PlayerRank`, `RankName`, `PlayerActive`), no accounts, cards or stops. Fields are both omitted and sent as `null`; date-times have no offset. Body (masked): `docs/nconnect/samples/playerinfo-search-cardswipe.sandbox.json` | N-06: PDF `$search` syntax confirmed for `CardSwipe` (O-15 / O-38 part); N-07 `RankName` / `PreferredName` / `LastName1` confirmed on the wire; O-34 search shape answered | O-41 (closed by D-37); Toast `swipeData` format (O-15); name / phone / email search (O-38); status and headers |
| V-7 | `GET …/api/v1/playerinfo/{playerId}` returns one `PlayerInfo` object (no wrapper) with the same fields as the V-6 search item: `PlayerID` + partial `PlayerProfile`; no cards, accounts, stops, `PinProtected` or `PlayerPrivacy`. Body (masked): `docs/nconnect/samples/playerinfo-by-id.sandbox.json` | N-07 player by ID path and shape confirmed; O-41 question 2 answered (no) | O-41 (closed by D-37); `$select=accounts`; status and headers |
| V-8 | `GET …/api/v1/PlayerInfo/{playerId}/Card` (in Swagger, `PlayerCard[]`) returns a plain array; `IdActive` present, `IdLost` / `IdExpiry` / `PinProtected` absent on an active card; `Track1` equals the value matched by `$search=CardSwipe=` (V-6). Body (masked): `docs/nconnect/samples/playerinfo-card.sandbox.json` | Card checks (UC-01) have a documented source; O-15: CardSwipe matches track 1; O-41 narrowed | O-41 (closed by D-37); Toast `swipeData` vs `Track1` (O-15); status and headers |
