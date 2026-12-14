# nConnect (Aristocrat OASIS) – Swagger export

Exported 2026-12-02. Read-only: no "Try it out" / "Execute", no requests to API endpoints, no credentials entered.
The only thing downloaded was the Swagger definition file.

## Source

| Item | Value |
|---|---|
| Swagger UI page | https://3p-wallet-svc3.dev.local:50143/ATI.nConnectOasis/swagger/ui/index |
| Page title | Swagger UI |
| API title (`info.title`) | ATI.Oasis.Web.API |
| Versions offered | v1 only (no version dropdown; footer: `[ base url: /ATI.nConnectOasis , api version: v1 ]`) |
| Definition URL | https://3p-wallet-svc3.dev.local:50143/ATI.nConnectOasis/swagger/docs/v1 |
| Spec format | Swagger 2.0 (Swashbuckle classic UI) |
| host / basePath / schemes | `3p-wallet-svc3.dev.local:50143` / `/ATI.nConnectOasis` / `https` |
| API base URL | https://3p-wallet-svc3.dev.local:50143/ATI.nConnectOasis |
| Size | 595,678 bytes, 276 paths, 260 definitions |
| Resources (tags) | Bonusing, BonusingMedia, ClientInfo, Configuration, FlashProxy, FloorTransactions, GeoComply, IdScan, Licensing, Marketing, Outlet, PlayerInfo, PropertyInfo, PropertyPrinting, QRCode, RevenueCenters, Roles, Storage, Utility |

Even though the API version is v1, the definition contains two `/api/v2/...` routes (the bulk POST transactions, see below).

**How the definition was obtained:** the page was opened in Chrome on the VM. The definition URL above was read from
the Swagger UI header and fetched once by the browser. It was saved unmodified as `swagger/swagger-docs-v1.json`.
Because the full definition was downloaded, the `endpoints/` folder (manual copy) was not needed.

## Authorization (what Swagger shows)

- **No `securityDefinitions`** in the definition. There is **no Authorize dialog**, so no token URL, grant type or scopes are documented.
- Every protected operation takes a header parameter `Authorization` (string, required). Its description is:
  "Please enter the token in this format 'Bearer [accesstoken]'".
- Each operation's description names a permission, e.g. `[Permission=GetPlayerPermission]`.
- **Token endpoint: not documented.** The only token-related operations are:
  - `PUT /api/v1/configuration/tokencredentials` (Configuration_token2). Body `TokenCredentials` {ClientId, ClientSecret, UserName, Password}, response 200 `TokenInformation` {Token, nCompassToken}.
  - `GET /api/v1/permissions/tokenpermissions` returns 200 Array[string].
- Optional headers on posting operations: `UserId` (integer), `ApplicationId` (integer), `AreaId` (integer),
  `GamingDate` (dateTime, "mm/DD/yyyy format along with ShiftId"), `LocationId` (integer, "Default value is ClientId provided in token's claim"), `Shift` (integer).

## OData query options

List and search endpoints do **not** declare query parameters (`$search`, `$select`, `$filter`, ...). Swashbuckle shows them as a
**body** parameter `options` of type `System.Web.Http.OData.Query.ODataQueryOptions[...]` (marked required).
Its `RawValues` model lists: Filter, OrderBy, Top, Skip, Select, Expand, InlineCount, Format, SkipToken. **There is no Search.**
Paged responses use `System.Web.Http.OData.PageResult[...]` {Items, NextPageLink, Count}.

## Endpoints of interest

All paths below are relative to the API base URL. The path parameter is spelled `{playerId}` everywhere, not `{PlayerID}`.
The PropertyInfo routes are spelled `propertyinfo` in lowercase, except `/api/v1/PropertyInfo/Tracking/{trackingID}`.

### Player lookup
| Requested | Status | Swagger |
|---|---|---|
| `GET PlayerInfo?$search=...` | documented / `$search` **not documented** | `GET /api/v1/PlayerInfo` [PlayerInfo_GETPOST], body `options` ODataQueryOptions[PlayerInfo], 200 PageResult[PlayerInfo]. The search fields CardSwipe, IdPrintedOnCard / IDPrintedOnCard: **not documented** (no occurrences in the definition). FirstName, LastName, Email and Phone exist only as model fields. |
| `GET PlayerInfo/{PlayerID}` (+ `$select=accounts`) | spelling differs | `GET /api/v1/PlayerInfo/{playerId}` [PlayerInfo_PlayerById], body `options`, 200 PlayerInfo. `$select`: not documented as a parameter. |
| `GET PlayerInfo/{PlayerID}/PlayerStop` | spelling differs (`{playerId}`) | `GET /api/v1/PlayerInfo/{playerId}/PlayerStop`, 200 Array[PlayerStop] {StopType, StopAction, StopActive, AuditList, RowVersion} |
| `GET PlayerInfo/PlayerLink/Merged` | **not in Swagger** | Related: `GET /api/v1/PlayerInfo/{playerId}/PlayerLink` (200 Array[PlayerLink]); `GET /api/v1/PlayerInfo/{playerId}/PlayerLinkID/{playerLinkType}` (playerLinkType integer(int32)); `DELETE /api/v1/PlayerInfo/{playerId}/PlayerLink/{playerLinkId}`; `GET /api/v1/propertyinfo/PlayerLinkType` (200 Array[PlayerLinkType] {RelationshipType, RelationshipName, RelationshipTypeActive}). The PlayerLink model has `MergeCreateDateTime` (date-time). |
| Status 301 / merged players | **not documented** | No 301 response anywhere. |

### Balances
| Requested | Status | Swagger |
|---|---|---|
| `GET PlayerInfo/{PlayerID}/Accounts` | spelling differs (`{playerId}`) | `GET /api/v1/PlayerInfo/{playerId}/Accounts` [PlayerInfo_Accounts], body `options`, 200 Array[PlayerAccountBalance] |
| `.../Accounts/AccountsType/{id}` | spelling differs | `GET /api/v1/PlayerInfo/{playerId}/Accounts/AccountType/{accountTypeId}`. The segment is `AccountType` (singular) and accountTypeId is a string. 200 PlayerAccountBalance |
| `.../Accounts/{accountId}` | documented | `GET /api/v1/PlayerInfo/{playerId}/Accounts/{accountId}`, 200 PlayerAccountBalance (also PUT) |
| `GET PropertyInfo/AccountTypes` | **not in Swagger** | Closest: `GET /api/v1/propertyinfo/Accounts` (200 Array[PropertyAccount] {AccountName, AccountType, CreditType{0,1,2,3}, AccountActive, CurrencyCode, AllowNegative, PinProtected, Transactions[PropertyTransactionType], ...}); `GET /api/v1/propertyinfo/AccountTypeTransactionTypes` (200 Array[PropertyAccount]); `GET /api/v1/configuration/accounttypestransactiontypes` (200 Array[PropertyAccount], no Authorization parameter declared) |

### Property
| Requested | Status | Swagger |
|---|---|---|
| `GET PropertyInfo` | **not in Swagger** | There is no root PropertyInfo route. |
| `PropertyInfo/Profile` | spelling differs (lowercase) | `GET /api/v1/propertyinfo/Profile`, 200 Array[PropertyProfile] {PropertyName, PropertyID string(byte), CurrencyCode, LocaleCode, TimeZone, BrandName, OpeningDate, ClosingDate, GpsLatitude, GpsLongitude, AccountingId, WebSite, PropertyActive, EIN, Code, CardPrefix, IsLocal, ...} |
| `PropertyInfo/Setting` | spelling differs (lowercase) | `GET/PUT /api/v1/propertyinfo/Setting` (200 Array[PropertySetting] {SettingID, SettingName, SettingValue, SettingValidation, SettingComment, ...}); `GET/PUT/PATCH /api/v1/propertyinfo/Setting/{settingName}`; `GET /api/v1/propertyinfo/SettingById`; `GET /api/v1/propertyinfo/SettingsHistory`; `PATCH /api/v1/propertyinfo/SettingsCollection` |
| `PropertyInfo/Settings` | **not in Swagger** | Only `Setting`, `SettingsHistory` and `SettingsCollection` exist. There are also `/api/v1/configuration/settings/{settingKey}` and `/api/v1/configuration/unauthenticatedsettings[/{settingKey}]`. |
| `PropertyInfo/PropertyTransaction` | **not in Swagger** | Closest: `GET /api/v1/propertyinfo/TransactionType`, 200 Array[PropertyTransactionType] {TransactionName, TransactionType, TransactionDescription, TransactionTypeActive, TransactionEffect integer{0,1,2,3}, ...} |
| Limits | models only | `AccountLimitBalance` {LimitId int32, RunningTotal double, ExpiresOn date-time, CheckSum string} appears in `PlayerBalance.AccountLimitBalances`. `RankLimit` {IsMinLimit, RankLimitId, AccountType int32, Amount double, IsDailyLimit, TransactionType int32} appears in `PropertyClubRank.RankLimits`, returned by `GET /api/v1/propertyinfo/ClubRanks` and `/ClubRanks/{id}`. `PositionLimit` appears in `PropertyEmployee.PositionLimits`. No dedicated limits endpoint. |

### Postings
| Requested | Status | Swagger |
|---|---|---|
| `POST PlayerInfo/{PlayerID}/Transactions` (`isidempotent`) | documented / `isidempotent` **not documented** | v1 `POST /api/v1/PlayerInfo/{playerId}/Transactions`: body `inputTransaction` Transaction (single), 200 System.Object. v2 `POST /api/v2/PlayerInfo/{playerId}/Transactions`: body `transaction` Array[Transaction]. No idempotency parameter or header anywhere. |
| `POST PlayerInfo/{PlayerID}/Accounts/{accountId}/Transactions` | documented (`{playerId}`) | v1: body `inputTransaction` Transaction. v2 `/api/v2/...`: body `transaction` Array[Transaction]. Both return 200 System.Object. |
| `GET .../Accounts/{accountId}/Transactions/ExternalTransactions/{externalTransactionId}` | documented | 200 Array[Transaction] |
| `GET .../Accounts/{accountId}/Transactions` with `$Search` | documented / `$Search` **not documented** | body `options` ODataQueryOptions[Transaction], 200 PageResult[Transaction]. Also `GET /api/v1/PlayerInfo/{playerId}/Transactions` and `/Accounts/{accountId}/Transactions/{transactionId}`. |

Transaction model: AccountId, TransactionId, TransactionType, ExternalTransactionId, Amount (number), Balance (number), Comment,
CreateDateTime, UserId, MachineId, LocationId, ExpirationDate, ReferenceTransactionId, ShiftId, SyncWithMaster, AccountName,
AccountType, GamingDate, NoExpirationOverrideDefaultDays, TransferTo, TransferFrom, DeviceType, IsAutomaticFundTransfer, AuditList, RowVersion.
All of these fields are optional, and the model has no required list.

### Errors
- **No error model, error codes or messages are documented.** Across all operations the only response codes are `200` (413 operations) and `204` (2 operations: POST CacheControllerItems). There are no 400, 401, 404, 409 or 500 responses.
- Error-like fields in the models: `PlayerInfo.ErrorCode` (string), `PlayerInfo.ErrorText` (string), `GeoComplyToken.ErrorCode` (integer enum 2, 10, 99) and `ErrorMessage`, and `PropertyGroup.ErrorMessage`.

### Endpoints that list types, settings or codes
- `GET /api/v1/propertyinfo/Accounts`: account types, with their transaction types
- `GET /api/v1/propertyinfo/AccountTypeTransactionTypes` and `GET /api/v1/configuration/accounttypestransactiontypes`
- `GET /api/v1/propertyinfo/TransactionType`: transaction types
- `GET /api/v1/propertyinfo/Setting` and `/Setting/{settingName}`: property settings
- `GET /api/v1/configuration/unauthenticatedsettings`, `/configuration/featuremastersettings`
- `GET /api/v1/propertyinfo/PlayerLinkType`, `/IdentificationTypes`, `/AddressTypes`, `/ContactTypes`, `/MemoTypes`, `/ExclusionTypes`, `/ClientTypes`, `/ImageTypes`, `/RedemptionTypes`
- Error codes: none

## Gaps and notes
- No auth scheme, token URL, grant type or scopes are documented (see Authorization).
- No non-2xx responses or error model.
- `$search` / `$Search`, the search fields (CardSwipe, IdPrintedOnCard), `$select` as a query parameter, and `isidempotent` are not documented.
- `PlayerLink/Merged`, `PropertyInfo` (root), `PropertyInfo/AccountTypes`, `PropertyInfo/Settings` and `PropertyInfo/PropertyTransaction` are not in Swagger.
- The definition also lists duplicate route-style paths that share an operationId with the templated routes, e.g.
  `/api/v1/PlayerInfo/{playerId}/AccountById` and `/Accounts/{accountId}` (PlayerInfo_AccountById),
  `/AccountByAccountTypeId` and `/Accounts/AccountType/{accountTypeId}`, `/api/v1/propertyinfo/SettingByPropertyName` and `/Setting/{settingName}`. They are recorded here exactly as they appear.

## Calls verified manually in the sandbox (2 Dec 2026)

Run by Plana with Hoppscotch against `https://3p-wallet-svc3.dev.local:50143`, reported as working.
Only the requests were exported; **no response bodies or headers were captured**. Credentials, card numbers and
player IDs are not recorded here: they live in user-secrets (D-35) or the test-data sheet.

| # | Call | Request as sent | What it proves | Still unknown |
|---|---|---|---|---|
| V-1 | Token | `POST /ATI.IdentityServer/issue/oauth2/token`, header `Authorization: Basic base64(clientId:clientSecret)`, body `grant_type=password&username=<user>&password=<password>&scope=urn:nC_realm` (sent as `text/plain` by the tool) | Endpoint path, password grant and Basic client auth match PDF p. 17 (N-04). **Sandbox Realm/scope = `urn:nC_realm`** (O-35). | `expires_in` and response shape (O-03); whether `application/x-www-form-urlencoded`, which the gateway sends, is accepted the same way (expected, not yet seen) |
| V-2 | Player search by printed card number | `GET /ATI.nconnectoasis/api/v1/playerinfo?$search=IdPrintedOnCard=<card number>`, `Authorization: Bearer <token>` | **`$search` works on this version** even though Swagger doesn't list it; the field spelling `IdPrintedOnCard` (PDF p. 99) is accepted (O-38 part). Path segments are accepted in lowercase. | Response shape (OData `PageResult` {Items, NextPageLink, Count} vs plain array) and casing (O-34); no-match response |
| V-3 | "CardSwipe" search | Exported request is **the same as V-2** (`$search=IdPrintedOnCard=…`) | Nothing beyond V-2 | Superseded by V-6 (real `CardSwipe` search, 3 Dec 2026) |
| V-4 | Player stops | `GET /ATI.nconnectoasis/api/v1/playerinfo/<playerId>/PlayerStop`, `Authorization: Bearer <token>` | Path and bearer auth (N-08) | Response for a player with / without a stop (PDF: 404 if none; Swagger: 200 only) |
| V-5 | Property account types (3 Dec 2026, run from the sandbox VM; **response body captured**: `samples/propertyinfo-accounts.sandbox.json`) | `GET /ATI.nConnectOasis/api/v1/propertyinfo/Accounts`, `Authorization: Bearer <token>` | Plain JSON array (no OData `PageResult` wrapper), **PascalCase** property names as in Swagger `PropertyAccount`, `AccountType` sent as a **JSON string**. Sandbox codes: **Points = `"1"`, Comps = `"2"`**, Cash `"3"`, Promo `"4"`, Discretionary `"5"`, FrontMoney `"6"`, Safekeeping `"7"`, CreditLine `"8"`, Folio `"9"`, Everi `"10"`, Sightline `"11"`, Bravo `"12"` (closes O-36). `AllowNegative: true` on Points and Comps (O-40). | Swagger fields `CreditType`, `AccountActive`, `PinProtected`, `Transactions`, `AuditList`, `RowVersion` are **absent** (not null), and `AllowNegative` is absent on the other accounts: DTOs must treat every field as optional. No transaction types returned (O-13 still needs `propertyinfo/TransactionType`). PROD codes not seen. HTTP status and headers not recorded. |
| V-6 | Player search by card swipe (3 Dec 2026, sandbox VM; **response body captured**, masked: `samples/playerinfo-search-cardswipe.sandbox.json`) | `GET /ATI.nconnectoasis/api/v1/playerinfo?$search=CardSwipe=<swipe value>`, `Authorization: Bearer <token>`. The value sent was the 18-digit card number as plain digits (no track sentinels). | **`$search=CardSwipe=` works** (O-15, O-38 part). Response is an OData `PageResult` with `Items` only (`NextPageLink` and `Count` absent), unlike V-5's plain array, so the wrapper depends on the endpoint. Each item has only `PlayerID` (JSON string) and a partial `PlayerProfile` (`FirstName`, `LastName1`, `PreferredName`, `FullName`, `PlayerRank` `"0"`, `RankName` `"Evergreen"`, `PlayerActive`, …): **no accounts, `Cards` or `Stop`**, so balances and stops need separate calls. Missing values are both left out (`PinProtected`, `PlayerPrivacy`, `PlayerVIP`, `MiddleName`, `LastName2`) and sent as explicit `null` (`ExternalSystemId`). Date-times have no offset (`2026-11-12T00:00:00`). Lowercase `ATI.nconnectoasis/.../playerinfo` accepted. | Whether an absent `PinProtected` / `PlayerPrivacy` means `false`, and whether a lost / inactive card still matches (O-41, closed by D-37); what Toast `swipeData` contains vs. this digit string (O-15); HTTP status and headers not recorded; no-match result |
| V-7 | Player by ID (3 Dec 2026, sandbox VM; **response body captured**, masked: `samples/playerinfo-by-id.sandbox.json`) | `GET /ATI.nconnectoasis/api/v1/playerinfo/<playerId>`, `Authorization: Bearer <token>`, same player as V-6 | Returns a single `PlayerInfo` object (no `PageResult` wrapper) with **exactly the same fields as the V-6 search item**: `PlayerID` + partial `PlayerProfile`. No `Cards`, accounts, `Stop`, `PinProtected` or `PlayerPrivacy`. So reading the player by ID does not give the card or PIN / privacy data either (answers O-41 question 2: no). | Where card status (`IdLost`, `IdActive`, `IdExpiry`) and `PinProtected` / `PlayerPrivacy` come from, and whether absent means `false` (O-41, closed by D-37); `$select=accounts` (PDF) not tried; HTTP status and headers not recorded |
| V-8 | Player cards (3 Dec 2026, sandbox VM; **response body captured**, masked: `samples/playerinfo-card.sandbox.json`) | `GET /ATI.nconnectoasis/api/v1/PlayerInfo/<playerId>/Card`, `Authorization: Bearer <token>`, same player as V-6 / V-7 | Documented in Swagger (`PlayerCard[]`, permission `GetPlayerCardPermission`). Returns a **plain array** of cards with `IdReaderType` `"0"`, `IdNumber` (10 hex chars, not the number used in V-6), `IdEncoding` `""`, `IdCreatedDateTime` (milliseconds, no offset), `IdCreatedStation`, `IdCreatedEmployee`, `IdActive: true`, `Track1`. **`Track1` equals the value that matched `$search=CardSwipe=` in V-6**, so CardSwipe matches track 1 content. `IdLost`, `IdExpiry`, `PinProtected`, `Track2`, `Track3` are absent on this active card. This is where the card checks (lost / inactive / expired) get their data. | Absent `IdLost` / `PinProtected` mean `false` (answered, D-37); what a lost or inactive card looks like; what Toast `swipeData` contains compared with `Track1` (O-15); which value is printed on the card (`IdPrintedOnCard`, V-2); HTTP status and headers |

## Calls verified in the sandbox (11–14 Dec 2026)

Run by Plana (with Claude Code) with `curl` from the sandbox VM, with a bearer token issued for the sandbox client.
**Status line, headers and body were saved for every call.** Masked bodies are in `samples/`. Card data, names, birth
dates, GUIDs and account IDs are masked; player IDs appear as the last 4 digits only. The test player used on 11 Dec
ends in …601; the test player used on 14 Dec ends in …9790 (the same player as V-6…V-8).

Connection notes:
- **TLS:** the server certificate (CN `3p-wallet-svc3.dev.local`, expires 30 Jan 2027) is issued by the private
  **"Aristocrat Technologies nConnect Root CA"**, which the VM does not trust. These calls skipped certificate
  validation (sandbox only, approved by Plana). The gateway must not: the root CA has to be installed on every gateway
  server (O-43).
- **Availability:** on 11 Dec every call returned 500 (nConnect could not log in to its SQL Server: "Login failed. The
  login is from an untrusted domain…"), fixed on the server side within minutes. On 12 Dec every call returned an HTML
  503 from `Microsoft-HTTPAPI/2.0` (site stopped), later no connection at all; back on 14 Dec. Error bodies:
  `samples/errors.sandbox.json`.
- **Latency** from the VM: 0.39–1.2 s per call (search by name 0.45–0.57 s, `$filter` 2.6 s, first posting 2.5 s,
  duplicate posting 0.76 s). See O-08.

| # | Call | Request as sent | What it proves | Still unknown |
|---|---|---|---|---|
| V-9 | Property data and permissions (11 and 14 Dec) | `GET …/api/v1/propertyinfo/Accounts`, `/ClubRanks`, `/PlayerLinkType`, `/TransactionType`, `/Setting`, `/Profile`, `/Shift`, `/AreaShift`, `/AccountTypeTransactionTypes`; `GET …/api/v1/permissions/tokenpermissions`; `GET …/api/v1/configuration/accounttypestransactiontypes` | `Accounts`, `ClubRanks` (`samples/propertyinfo-clubranks.sandbox.json`) and `PlayerLinkType` return 200. **`TransactionType`, `Setting`, `Profile`, `Shift`, `AreaShift`, `AccountTypeTransactionTypes` return 401**: the sandbox client is not granted those permissions (O-44). `tokenpermissions` returns `[]`. **`configuration/accounttypestransactiontypes` returns 200 with the full transaction-type list per account** (`samples/configuration-accounttypestransactiontypes.sandbox.json`); for Points and Comps: Reward `1`, **Deposit `2`** (effect 0), Transaction Adjustment `3`, **Withdraw `5`** (effect 1), Expire `6`, Void `7` (+ CEP In `13`, NCEP In `15` on Points). `TransactionEffect` reads as 0 = adds, 1 = deducts, 2 = either (from the descriptions; not documented). ClubRanks: 5 ranks; `RankLimits` for Points (`AccountType` 1) and Comps (2) are all on **`TransactionType` 4**, which is not in the Points/Comps transaction list (O-42). In RankLimits, `AccountType` and `TransactionType` are JSON numbers, not strings. | O-37 (settings, EndOfDay) needs the missing permissions; meaning of `TransactionType` 4 and whether rank limits apply to Withdraw `5` (O-42) |
| V-10 | Token response (14 Dec) | `POST /ATI.IdentityServer/issue/oauth2/token` (as V-1) | Body (`samples/token-response.sandbox.json`): **`expires_in: 86399`** (24 h; the JWT's `nbf`/`exp` are 86,400 s apart), **`token_type: "urn:ietf:params:oauth:token-type:jwt"`** (not `Bearer`; the API still expects `Authorization: Bearer <token>`), `refresh_token: null`. An expired token gets 401 `{"Message":"Authorization has been denied for this request."}`. Closes O-03 for the sandbox. | PROD lifetime |
| V-11 | Player reads and searches (11 Dec, player …601; 14 Dec, player …9790) | `GET …/playerinfo/<id>`, `…?$select=accounts`, `…/Accounts`, `…/Accounts/AccountType/{1,2}`, `…/PlayerStop`, `…/Card`, `…/PlayerLink`, `…/Email`, `…/Phone`, `…/Transactions`; `GET …/playerinfo?$search=FirstName=…`, `LastName=…`, `Phone=…`, `Email=…`, `LastName1=…`, `NoSuchField=…`, `CardSwipe=<no match>`; `$filter=PlayerProfile/LastName1 eq '…'`; `$top=3` | **Accounts** (`samples/playerinfo-accounts.sandbox.json`): plain array with one `PlayerAccountBalance` {`PlayerAccount[]` {AccountId string, AccountName, AccountType string, ExpirationDays, AccountActiveField, AccountOwnership}, `PlayerBalance[]` {AccountId, AccountFrozenDate null, **AccountBalance**}}; **`AccountAvailability`, `AccountLimitBalances`, `CompLocId` absent** for both players. `AccountType/{id}` returns one object (no array). **`$select=accounts` works**: profile + `PlayerAccountBalance` in one call (`samples/playerinfo-by-id-select-accounts.sandbox.json`). **Search** (O-38): `FirstName=`, `LastName=` match; `Phone=`, `Email=` give 404 E20040 for an unknown value; **an unknown field (`LastName1=`, `NoSuchField=`) is ignored and returns every player** (1,024 items, 5.7 s); a found result carries `NextPageLink`. No match → 404 E20040. No stop / link / email / phone → 404 E20041 (not an empty array); unknown player → 404 E20041, or 400 E10101 on `/Accounts` (`samples/errors.sandbox.json`). `…/Transactions` → 401 (O-44). | A player with a stop, PIN, privacy or lost card set; `AccountLimitBalances` when a limit has been used (O-02) |
| V-12 | Idempotent posting rejected for type 4 (14 Dec, player …9790, Comps) | `POST …/PlayerInfo/<id>/Transactions?isidempotent=true`, `TransactionType "4"`, Amount 1.00 | 400 **E10201** "Idempotent transactions for points and comps are only supported for deposit and withdraw transaction types." Nothing posted. | — |
| V-13 | Idempotent posting (14 Dec, player …9790, Comps; full exchange in `samples/playerinfo-transactions-post.sandbox.txt`) | Same POST with **Withdraw `"5"`, Amount `1.00`** (positive), sent twice with the same `ExternalTransactionId` (18 chars); then **Deposit `"2"`, Amount `1.00`, `ReferenceTransactionId` = the debit's TransactionId**, sent twice; balance read after each post | **`isidempotent=true` is supported** (O-39): first send **201 Created**, duplicate **200 OK**, both with the same `Location: …/playerinfo/<id>/transactions/<TransactionId>`; the duplicate is **not posted again** (balance moved once). Body is `text/plain` `Transaction added.`: **the TransactionId is only in the `Location` header**. Withdraw with a positive Amount deducts; Deposit with a positive Amount adds and accepts `ReferenceTransactionId`. The Withdraw took the balance from 0.00 to **−1.00 without any error** (D-36). Balance restored to 0.00. `GET` on the `Location` URL → HTML 404. `GET …/Transactions/ExternalTransactions/<id>` → 401 (O-44). | Whether OASIS limits apply to Withdraw (O-42); timeout recovery without the lookup (O-45); refund type Deposit vs Void (O-13) |
| V-14 | Calls refused in V-9…V-13, again after Aristocrat granted the permissions (14 Dec, new token; player …9790, Comps) | `GET …/PlayerInfo/<id>/Accounts/<accountId>/Transactions/ExternalTransactions/<V-13 debit id>` and `/<unknown id>`; `…/Accounts/<accountId>/Transactions`, `…/Transactions/<transactionId>`; `…/PlayerInfo/<id>/Transactions`; `propertyinfo/TransactionType`, `Setting`, `Setting/{PtsPerDollar, TimeRollover, Server.TimeZone, NoSuchSetting}`, `Profile`, `Shift`, `AreaShift`, `AccountTypeTransactionTypes`; `permissions/tokenpermissions` | **All 200 except `AccountTypeTransactionTypes` (still 401, not needed)** (O-44 closed for the sandbox). **ExternalTransactions lookup:** plain array with the V-13 debit (1.08 s); unknown id → **404 E20041** (0.46 s). Transaction rows: `Amount` **signed** (Withdraw −1.00, Deposit +1.00, both posted positive), **no `ReferenceTransactionId`**, `UserId` of the posting user, `CreateDateTime` in **server local time** (06:57 for a 14:57 UTC posting) without offset; lists newest first with `NextPageLink` `$skip=<TransactionId>`; `AccountId` is `""` in the per-player list (`samples/playerinfo-transactions-reads.sandbox.json`). **TransactionType** (`samples/propertyinfo-transactiontype.sandbox.json`): Redeem `4` "in exchange for something", Withdraw `5` "for nothing in exchange" (O-42). **Settings by name** (`samples/propertyinfo-setting-by-name.sandbox.json`): **`PtsPerDollar` `400`**, **`TimeRollover` `3:00 AM`**, **`Server.TimeZone` `Pacific Standard Time`**; unknown name → 404 E30152 (O-37). `Profile`: property "Blue Lake Casino", `TimeZone` empty. `Shift` / `AreaShift`: pit and slot shifts (not the gaming day). The **full `Setting` list (1,191 entries) returns credentials in clear text** (`Password`, `ReportingServicesPwd`, `SpeedMedia - nConnectClientSharedSecretKey`, …): not recorded (O-46). `tokenpermissions` still `[]`; the roles are in the JWT `role` claim. | That `TimeRollover` is the gaming-day boundary for the limits (O-37, O-02); PROD values and permissions |

Still to capture: a test player with a stop, PIN protection, privacy and a lost card **set** (D-37); `AccountLimitBalances`
after limited spending (O-02); a Withdraw above a rank limit once O-42 is answered.
