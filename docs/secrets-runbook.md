# Secrets and endpoint configuration runbook (D-35)

Who: Plana developers (DEV) and the ECL/Plana administrators of the SANDBOX-QA and PROD servers.

## 1. Where each value lives
| Kind | Examples | DEV | SANDBOX-QA / PROD |
|---|---|---|---|
| Endpoints and tuning (not secret) | nConnect host, token endpoint, Realm, Toast API host, timeouts | `appsettings.Development.json` | `appsettings.SandboxQa.json` / `appsettings.Production.json` (committed, reviewed in PRs) |
| Business rules (not secret) | limits, lookup methods, tender GUIDs | `appsettings.Development.json`, section `Properties` (until PostgreSQL before UAT, D-40) | `appsettings.SandboxQa.json` / `appsettings.Production.json`, section `Properties` (same) |
| Credentials | see §2 | `dotnet user-secrets` | DPAPI file `D:\PlanaGateway\config\secrets.dpapi` |
| Private keys | IIS TLS certificate, any client certificate | dev certificate | `Cert:\LocalMachine\My`, non-exportable; config holds the thumbprint only |

Load order on servers: appsettings → environment variables → command line → **DPAPI file (wins)**.
The environment is chosen by `ASPNETCORE_ENVIRONMENT` (Api, set in `web.config`) and `DOTNET_ENVIRONMENT` (Workers,
set in the service's environment): `SandboxQa` or `Production`.

## 2. Credential keys
| Key | Used by | Status |
|---|---|---|
| `NConnect:ClientId`, `NConnect:ClientSecret` | nConnect token (p. 17) | In use (`NConnectOptions`) |
| `NConnect:Username`, `NConnect:Password` | nConnect service account (p. 17) | In use (`NConnectOptions`) |
| `Toast:ClientId`, `Toast:ClientSecret` | Toast API client (P1.5.1), used by the Workers only | In use (`ToastApiOptions`); needed once `MenuSync:Enabled` is true. Sandbox values received 31 Dec 2026 (client CUSTOM-ECL; host `ws-sandbox-api.eng.toasttab.com` in the Workers appsettings). PROD values: not received |
| `Toast:InboundApiKey` | Toast → gateway static key (D-34), 32 to 255 characters | In use (`ToastInboundOptions`) |
| `Toast:InboundApiKeyPrevious` | Previous key, only while Toast switches | In use; remove after the switch |
| `PlayerToken:Keys:<id>:Key` | Opaque player token (D-42), 32 random bytes in Base64 | In use (`PlayerTokenOptions`) |
| `Toast:WebhookSecrets:<subscription>` | Webhook HMAC (T-30) | Name provisional |
| `ConnectionStrings:Gateway` | PostgreSQL | Name provisional; prefer Integrated Security where possible |

Keep this table in sync when an options class is added. Values are never logged; options validators never echo them.

## 3. DEV machine
```powershell
dotnet user-secrets set "NConnect:ClientSecret" "<simulator value>" --project src/Plana.Toast.Gateway.Api
dotnet user-secrets list --project src/Plana.Toast.Gateway.Api
```
To run the Api on DEV, also set `Toast:InboundApiKey` and `PlayerToken:Keys:1:Key`. New random value (32 bytes, Base64):
```powershell
$b = New-Object byte[] 32; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); [Convert]::ToBase64String($b)
```
Api and Workers share the id `plana-toast-gateway`, so one set covers both. Only simulator (WireMock) and Toast sandbox
values go on a laptop, never SANDBOX-QA or PROD credentials.

nConnect sandbox (DEV and SANDBOX-QA): endpoints are in the committed appsettings files; the client ID/secret and
service user/password are the Aristocrat-issued sandbox values (ask the Plana lead; never paste them into git or tickets).

## 4. Server: first-time setup
1. Create the IIS app pool (`PlanaToastGateway`) and the Workers service (`PlanaToastGatewayWorkers`), running as
   their virtual accounts. Other names: pass them to the script.
2. As administrator: `.\deploy\Set-SecretsAcl.ps1` (creates `D:\PlanaGateway\config` with access for
   Administrators/SYSTEM (full) and the two identities (read)).
3. For each key in §2: `.\deploy\Set-GatewaySecret.ps1 -Key 'NConnect:ClientSecret'` (value is prompted twice, hidden).
4. Check: `.\deploy\Set-GatewaySecret.ps1 -List` (key names only).
5. As administrator, once: `New-EventLog -LogName Application -Source 'Plana Toast Gateway'` (warnings go to the Event Log),
   and give the app pool identity write access to `D:\PlanaGateway\logs`.
6. Recycle the app pool, restart the service, and check `/health`.

The file can be decrypted only on the server that wrote it. A restored backup or a new VM must be re-provisioned (step 3);
the file is not portable on purpose.

## 5. Rotation
1. Get the new value from the issuer (Aristocrat, Toast) or generate it (inbound API key).
2. `.\deploy\Set-GatewaySecret.ps1 -Key '<key>'`, then recycle the app pool and restart the service.
3. For the inbound API key, agree a switch window with Toast (D-34): put the old value in `Toast:InboundApiKeyPrevious`
   during the window, then remove it.
4. For the player-token key, add the new key under a new id, set `PlayerToken:CurrentKeyId` to it, and set
   `PlayerToken:Keys:<old id>:AcceptUntil` to the end of the next business day (D-30). Remove the old key afterwards.

## 6. TLS certificate
Import the PFX into `Cert:\LocalMachine\My` without the exportable flag, bind it in IIS, delete the PFX copy. If a
client certificate is ever needed, grant its private key to the two identities and configure the thumbprint.

## 7. Troubleshooting (the host fails at startup on purpose)
| Message | Cause | Fix |
|---|---|---|
| `Secrets file not found` | File missing or `Secrets:FilePath` wrong | Provision (§4) or fix the path in appsettings |
| `could not be decrypted on this machine` | File copied from another server, or wrong entropy | Re-provision on this server |
| `does not contain a valid JSON object` | File edited by hand | Recreate with the script |
| Access denied | Identity not in the folder ACL | Re-run `Set-SecretsAcl.ps1` with the right names |

Security note: machine-scope DPAPI means local administrators of the server can decrypt the file; the folder ACL limits
everyone else. Restrict server admin rights accordingly.
