# Toast ↔ Aristocrat OASIS Integration Gateway

.NET 10 (LTS) / ASP.NET Core gateway that lets Toast POS look up casino players and pay F&B checks with
OASIS points and comp dollars through the Aristocrat nConnect API. Delivered as a custom Toast
integration requested by ECL Entertainment (The Nash Casino first; Kentucky property later).
Built by Plana Technologies.

Hard constraints: answer Toast in 500 ms average / 5 s maximum · never pay player value out as cash ·
use only what Toast officially documents · every rule configurable per property.

## Tech stack
- .NET 10 (LTS), ASP.NET Core Minimal APIs, C# 14, System.Text.Json (source generators), FluentValidation
- PostgreSQL + EF Core (Npgsql). No external cache tool: reference data lives in PostgreSQL.
- Resilience: Microsoft.Extensions.Http.Resilience (Polly v8)
- Logging: Serilog (rolling files + Windows Event Log); tracing: OpenTelemetry
- Hosting: on-prem Windows Server + IIS (ASP.NET Core Hosting Bundle, in-process) in the casino DMZ.
  Background jobs run in a separate .NET Worker Service installed as a Windows Service.
- Environments: DEV, SANDBOX-QA, PROD (one IIS server each)
- Tests: xUnit v3 on Microsoft.Testing.Platform (opted in via `global.json`) · WireMock.Net as nConnect simulator ·
  Postman collection as Toast simulator
- Toast OpenAPI files: downloaded to `specs/` (git-ignored); check SHA-256 against `docs/spec-traceability.md` §1
- Package versions: central in `Directory.Packages.props`; shared build settings in `Directory.Build.props`
- DEV database: local PostgreSQL instance
- CI/CD: GitHub Actions; deploy through a self-hosted runner on the DMZ jump box (WinRM over HTTPS)

## Commands
- Build: `dotnet build Plana.Toast.Gateway.sln -warnaserror`
- Tests for one project: `dotnet test tests/Plana.Toast.Gateway.<Project>.Tests` (e.g. `Application.Tests`)
- All tests: `dotnet test`
- Run API: `dotnet run --project src/Plana.Toast.Gateway.Api`
- Run workers: `dotnet run --project src/Plana.Toast.Gateway.Workers`
- Add migration: `dotnet ef migrations add <Name> -p src/Plana.Toast.Gateway.Infrastructure -s src/Plana.Toast.Gateway.Api`
- Format: `dotnet format`

## Solution layout
- `src/*.Api` – Toast endpoints (`/toast/loyalty`, `/toast/webhooks/orders`), admin API,
  inbound middleware, health checks. Thin: no business rules.
- `src/*.Application` – one handler per Toast transaction type; mapping & business rules engine; reconciliation logic
- `src/*.Contracts.Toast` – Toast Loyalty API 1.1.0 DTOs
- `src/*.Adapters.NConnect` – player-system adapter (D-18): typed nConnect client, token provider, resilience
  pipeline, 301 (merged player) handling. Application never references Adapters.* or Infrastructure; only Api and
  Workers (composition roots) do.
- `src/*.Infrastructure` – EF Core ledger, idempotency store, per-property configuration, Toast API client
- `src/*.Workers` – reference-data sync, Orders API polling, nightly reconciliation
- `tests/` – mirrors `src/` one-to-one (`tests/<Project>.Tests`), plus contract and simulator tests
- `docs/spec-traceability.md` – official source for every Toast / nConnect item used in code (D-21)

## Architecture rules (non-negotiable)
- Use Clean Architecture pattern
- Only use Toast capabilities in Toast's official docs. If behavior is not documented, stop and ask.
- Points and comps go through the Toast **Loyalty API** as check-level discounts (D-38); the Tender API is not used.
  Every discount must have an OASIS posting: no discount without a debit.
- Restaurant is identified by Toast-Restaurant-External-ID.
- Toast requests are idempotent by Toast-Transaction-GUID + Toast-Transaction-Type
  (unique index in the ledger); a replay for the same player returns the stored response;
  for a different player it is refused, never posted, and logged (D-05). Exception: lookups (LOYALTY_INQUIRE,
  LOYALTY_SEARCH) post nothing and always read fresh data (D-41).
- nConnect debits/credits use `PlayerInfo/{playerId}/Transactions?isidempotent=true` with a unique
  ExternalTransactionId (max 20 chars). After a timeout, look the posting up by ExternalTransactionId; never blind-retry.
  (`isidempotent` is not in the sandbox Swagger but works: 201 new / 200 duplicate, only for Deposit and Withdraw
  types, V-13. The lookup works since V-14 (404 E20041 = not posted).) Recovery is lookup only, never a re-sent POST
  (D-46): found = POSTED; not found or unknown = redemption rejected, entry stays PENDING for the sweeper.
- A REDEEM with a points and a comps redemption posts both in parallel, inside the per-check lock (D-47).
- Credits always carry ReferenceTransactionId = original debit. Refunds never go to cash.
- Voids and refunds return value for the whole check only (D-15). Toast does not document refunds: don't assume behavior
  (O-49, O-54).
- The daily comp limit caps the comp offer and is checked again before posting; an over-limit redemption posts nothing
  and goes in `rejectedRedemptions`. Use the player system's remaining limit when it provides one; otherwise the
  per-property limit from `IPropertySettingsProvider` (D-48). It works exactly like the OASIS rank limits: per player
  and club rank, per transaction and per gaming day, counting everything the player spent that day as read from OASIS,
  for Comps and Points (D-49). Whether OASIS counts Withdraw 5: O-42.
- nConnect token is renewed in the background (assume ~60 s lifetime); never fetched on the hot path.
- nConnect per-call timeout ~2 s; the whole Toast request must fit in 5 s including retries.
- Toast handlers never wait on a Toast API call: menus, configuration and employees are synced to PostgreSQL.
- The loyalty account identifier we return is an opaque token, never a raw player ID or card number.
- Webhooks: verify Toast-Signature, persist, return 2xx within 2 s, process asynchronously.
- Never hard-code property values ($500 / $300 limits, lookup methods, alcohol rules): read per-property configuration
  through `IPropertySettingsProvider` (appsettings section `Properties` until it moves to PostgreSQL before UAT, D-40).

## Coding conventions (deviations from defaults only)
- Nullable reference types on; warnings are errors
- `async` end to end; pass `CancellationToken` through every layer
- `Result<T>` for expected outcomes (declines, insufficient balance, over limit); exceptions only for unexpected failures
- Money as `decimal`, rounded half-even to cents (as Toast does); points as `long`
- Options pattern for config; typed `HttpClient` via `IHttpClientFactory` only
- File-scoped namespaces; one public type per file

## Security & data
- Never log card swipe data, tokens, API keys, full names or full player IDs (mask or hash them)
- No secrets in code, appsettings or git; on the server they are DPAPI-protected
- Do NOT commit the nConnect API PDF (ATI internal use only, watermarked). Reference page numbers instead.
- Player data stays on property (on-prem PostgreSQL)

## Domain glossary
- **Player**: OASIS loyalty member · **PlayerID**: OASIS player key
- **Points**: gameplay balance; dollars = points ÷ PointsPerDollar (OASIS setting)
- **Comp dollars**: casino-awarded balance; daily limit from OASIS, or per property when OASIS gives none (D-48)
- **Offer / redemption**: points or comps applied to a Toast check as a loyalty discount (D-38)
- **Tender**: payment method on a Toast check; not used for points or comps (D-38)
- **Gaming day**: OASIS business day (EndOfDay / TimeZone); differs from Toast businessDate
- **Ledger**: gateway table linking Toast GUIDs ↔ ExternalTransactionId ↔ OASIS TransactionId
- **D-xx / O-xx**: decision / open item IDs listed in `docs/scope.md`

## Definition of done
- Builds with zero warnings; all tests pass
- Each handler covers happy path, every alternate flow in its use-case doc, nConnect timeout and idempotent replay
- Acceptance criteria checked off in the use-case doc
- New decisions and open items added to `docs/scope.md`

## Ask before
- Assuming an answer to any **open item (O-xx)** in `docs/scope.md`
- Adding a NuGet package, changing the DB schema or any Toast-facing contract
- Changing deployment scripts, IIS configuration or GitHub workflows

## Reference docs (read when relevant)
- Scope, phases, decisions (D-xx), open items (O-xx): `docs/scope.md`
- Use cases UC-01 to UC-04: `docs/use-cases/`
- Secrets, keys and per-environment endpoints (D-35): `docs/secrets-runbook.md`

## nConnect (Aristocrat OASIS) API reference
- Summary and endpoint checks: `docs/nconnect/README.md`. Read this first.
- Raw definition: `docs/nconnect/swagger/swagger-docs-v1.json` (Swagger 2.0, 276 paths, ~596 KB, SHA-256 in
  `docs/spec-traceability.md` §4). Do NOT read the whole file. Query it with PowerShell (jq is not installed here):
  - `$s = Get-Content docs/nconnect/swagger/swagger-docs-v1.json -Raw | ConvertFrom-Json`
  - list paths: `$s.paths.PSObject.Properties.Name | Select-String PlayerInfo`
  - one operation: `$s.paths.'/api/v1/PlayerInfo/{playerId}/Accounts'.get | ConvertTo-Json -Depth 6`
  - one model: `$s.definitions.'nConnect.Resources.PlayerInfo.Entities.Transaction' | ConvertTo-Json -Depth 6`
  - Models live under `nConnect.Resources.PlayerInfo.Entities.*` and `ATI.Oasis.Web.API.PropertyInfo.Entities.*`.
- Per-item status (PDF row vs Swagger): `docs/spec-traceability.md` §3 and §4.
- Rules: keep nConnect field names, casing and types exactly as in the definition. Path parameter is `{playerId}`.
  PropertyInfo routes are lowercase `/api/v1/propertyinfo/...`. Swagger is the source for paths, field names and
  types; the PDF for behavior Swagger doesn't describe. If they conflict, don't pick one: it is an open item.
- Not documented in Swagger (don't assume): token endpoint and grant type, `$search` and the CardSwipe /
  IdPrintedOnCard search fields (verified: O-38 closed), `isidempotent` (verified: O-39 closed), the transaction POST response body (verified, V-13), 301 and error
  responses (only 200 and 204 are listed).
- Verified by sandbox calls V-9…V-13 (11–14 Dec 2026, `docs/nconnect/README.md`): token `expires_in` 86399 (24 h),
  `token_type` `urn:ietf:params:oauth:token-type:jwt` (V-10); name / phone / email `$search` (an unknown search field
  returns every player, V-11); player `Accounts` and `$select=accounts` (`AccountBalance` only, V-11); transaction
  types from `configuration/accounttypestransactiontypes` (Deposit `"2"`, Withdraw `"5"`, V-9); idempotent POST
  returns `text/plain` with the TransactionId only in `Location` (V-13); error bodies `{ErrorCode, ErrorDescription,
  AdditionalInformation}` or HTML (`samples/errors.sandbox.json`). The server certificate needs the Aristocrat nConnect
  Root CA (O-43).
- Verified by V-14 (14 Dec 2026, after Aristocrat granted the permissions, O-44 closed): ExternalTransactions lookup
  (array; no match 404 E20041), transaction lists, `propertyinfo/TransactionType` (Redeem `"4"`, Withdraw `"5"`),
  settings by name: `PtsPerDollar`, `TimeRollover`, `Server.TimeZone` (O-37). nConnect date-times are server local time.
  Read settings only by name: the full `propertyinfo/Setting` list contains credentials (O-46); never log or store it.
- Verified by manual sandbox calls (`docs/nconnect/README.md` V-1…V-8, `spec-traceability.md` §5): token flow with
  sandbox Realm `urn:nC_realm`, `$search=IdPrintedOnCard=…`, `$search=CardSwipe=…` (V-6),
  `playerinfo/{playerId}/PlayerStop`, and `propertyinfo/Accounts` (V-5: Points AccountType `"1"`, Comps `"2"`).
  Bodies in `docs/nconnect/samples/`. Responses are PascalCase; the wrapper depends on the endpoint (search:
  `PageResult` with `Items` only; V-5: plain array); missing values are either left out or sent as `null`, so every
  DTO field is optional and nullable. Search returns only `PlayerID` + a partial `PlayerProfile` (no accounts, cards
  or stops; an absent boolean means `false`, D-37); `playerinfo/{playerId}` (V-7) returns the same fields as one
  object, no wrapper; card data (`IdActive`, `Track1`, …) comes from `playerinfo/{playerId}/Card` (V-8, plain array).
  `Track1` is card swipe data: never log, store or return it. V-1…V-4 verified requests only.
- Never call the nConnect dev host (3p-wallet-svc3.dev.local) from code or tests without asking.
