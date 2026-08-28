# Getting started — install, run, and see what works

**Audience:** anyone who wants to stand this up and try it, including for the first time.
**Time:** about 20 minutes.
**Result:** a running server, an administrator account you can log in as, and a checklist you
can run yourself to see exactly which features are finished and which are not.

This is the evaluation path. For production deployment — TLS, backups, hardening — read the
[deployment guide](deployment.md) instead.

---

## Read this first: a new install cannot let you in

A freshly migrated database has **five roles and zero users**, and the server **refuses every
login until a licence is installed**. Both of the ways out of that state sit behind the
authenticated admin API, which you cannot reach without logging in:

- Creating the first administrator needs a session.
- Installing the licence that would permit a session needs a session.

So a new deployment cannot reach its own first login. Step 4 breaks the cycle with a
bootstrap tool that writes both directly to the database. **You cannot skip it**, and nothing
in the earlier steps will appear broken — the server starts, reports healthy, and rejects
every credential you try.

This is a real gap in the product, not a quirk of this guide. See
[What is not finished](#what-is-not-finished).

---

## Step 1 — Prerequisites

| You need | Check it with | Notes |
| --- | --- | --- |
| Docker with Compose v2 | `docker compose version` | For the container path. |
| .NET 8 SDK | `dotnet --version` → `8.0.x` | Needed for migrations and the bootstrap tool even on the container path. |
| `dotnet-ef` 8.0.10 | `dotnet ef --version` | Install: `dotnet tool install --global dotnet-ef --version 8.0.10` |
| A free TCP port 8443 | `ss -lnt \| grep 8443` | The server publishes here on loopback. |

If port **5432** is already used by a local PostgreSQL, stop it for the duration or change
the published port in step 3 — otherwise the container's database silently loses the race and
your tools connect to the wrong server.

```bash
git clone https://github.com/gurungsandex/messenger.git
cd messenger
```

---

## Step 2 — Prove the code is sound before deploying it

Run the test suite first. It takes about 90 seconds and tells you whether the problem is your
environment or the code, which is worth knowing before anything is containerised.

```bash
dotnet build Messenger.CrossPlatform.slnf
dotnet test Messenger.CrossPlatform.slnf
```

Expect **270 passing, 61 skipped**. The skipped ones need a database and are covered in
step 7. (`Messenger.CrossPlatform.slnf` excludes the two Windows-only WPF projects — see
[step 8](#step-8-windows-only-run-the-wpf-apps) if you have a Windows machine and want to run
those too.)

---

## Step 3 — Configure and start

```bash
cp deploy/.env.example .env
```

Edit `.env` and fill in three values:

```bash
POSTGRES_PASSWORD=<openssl rand -base64 24>
KEYSTORE_PASSPHRASE=<openssl rand -base64 32>
VENDOR_PUBLIC_KEY=PLACEHOLDER
```

> `VENDOR_PUBLIC_KEY` is deliberately a placeholder for now. Step 4 generates the real one;
> the server cannot validate a licence until it matches, and until then every login is
> refused with `LIC-101`.
>
> `KEYSTORE_PASSPHRASE` protects the root encryption key and the audit signing key. **It is
> not rotatable.** Lose it and every message and file is permanently unreadable — database
> backups will not save you.

Start the stack with the database published to loopback, which the setup steps need:

```bash
docker compose -f docker-compose.yml -f deploy/docker-compose.setup.yml up -d --build
```

The base compose file does not publish PostgreSQL at all — the overlay is only for setup, and
step 6 puts it back.

Confirm the server is up. It will start even though nothing is provisioned yet:

```bash
curl -fsS http://127.0.0.1:8443/health/ready    # → Healthy
```

Not healthy? Jump to [Troubleshooting](#troubleshooting).

---

## Step 4 — Apply the schema, then bootstrap

**Migrations never run automatically**, by design — an unattended restart must not reshape a
production database. Apply them yourself:

```bash
export MESSENGER_CONNECTION='Host=127.0.0.1;Port=5432;Database=messenger;Username=messenger;Password=<POSTGRES_PASSWORD>'

dotnet ef database update \
  --project src/Messenger.Data \
  --startup-project src/Messenger.Server
```

Six migrations apply, ending in `Done.`

> An `SRV-102: 'KeyStore:Passphrase' is not configured` line appears here. **This is normal.**
> The tool builds the app to read its model and does not get the server's environment. The
> migrations still apply — the last line is what matters.

Restart the server once so it seeds the five built-in roles, which the bootstrap needs:

```bash
docker compose restart server
sleep 10
```

Now break the cycle. This issues an evaluation licence, installs it, and creates the first
administrator:

```bash
dotnet run --project tools/Messenger.Bootstrap -- \
  --connection "$MESSENGER_CONNECTION" \
  --admin-username admin \
  --admin-password 'choose-a-long-password' \
  --customer 'Your Company' \
  --seats 25 \
  --days 90
```

It prints a line like:

```
Licensing__VendorPublicKey=7LBtI1ZLDRwm58vb7D1sd7TS1jX3tEL1UI8iZim2wpQ=
```

Put that value into `.env` as `VENDOR_PUBLIC_KEY`, replacing `PLACEHOLDER`, and restart:

```bash
docker compose -f docker-compose.yml -f deploy/docker-compose.setup.yml up -d
```

The licence is signed by a key pair the tool generated on your machine. That is fine for
evaluation and is **not** how a real licence works — a production licence is vendor-signed
and you are given the public key.

---

## Step 5 — Log in and confirm it works

```bash
curl -s -X POST http://127.0.0.1:8443/api/auth/login \
  -H 'Content-Type: application/json' \
  -d '{"username":"admin","password":"choose-a-long-password",
       "deviceFingerprint":"laptop-01","deviceName":"CLI"}'
```

A working response:

```json
{"sessionToken":"401rhf01DTDW...","userId":"38dd3fbe-...","displayName":"admin",
 "expiresAt":"2026-08-12T07:37:06Z","idleTimeoutSeconds":900,"mustChangePassword":false}
```

Save the token — **every** authenticated call needs both headers, and the device fingerprint
must match the one you logged in with:

```bash
export TOKEN='401rhf01DTDW...'
export AUTH=(-H "X-Session-Token: $TOKEN" -H "X-Device-Fingerprint: laptop-01" -H "Content-Type: application/json")
```

Getting `AUTH-101`? The account or password is wrong. `LIC-101`? `VENDOR_PUBLIC_KEY` does not
match the licence — recheck step 4.

---

## Step 6 — Close the database again

Setup is done, so stop publishing PostgreSQL:

```bash
docker compose up -d
```

The database is now reachable only from the compose network. Re-add the overlay whenever you
need host access again.

---

## Step 7 — See what actually works

Each command below either works or fails in a specific, informative way. Run them in order.

### Works: licence and server state

```bash
curl -s "${AUTH[@]}" http://127.0.0.1:8443/api/admin/license
curl -s "${AUTH[@]}" http://127.0.0.1:8443/api/admin/health
```

Expect `"state": "Valid"`, your seat count, and live counts of users, groups, and messages.

### Works: user and group management

```bash
curl -s -X POST "${AUTH[@]}" \
  -d '{"username":"alice","displayName":"Alice","email":"alice@example.test",
       "initialPassword":"alice-long-password-1"}' \
  http://127.0.0.1:8443/api/admin/users        # → 201 Created

curl -s -X POST "${AUTH[@]}" \
  -d '{"name":"Engineering","description":"Eng team"}' \
  http://127.0.0.1:8443/api/admin/groups       # → 201 Created

curl -s "${AUTH[@]}" http://127.0.0.1:8443/api/admin/users
```

### Works: role-based access control

Make an ordinary user and confirm they are refused an admin route:

```bash
dotnet run --project tools/Messenger.Bootstrap -- \
  --connection "$MESSENGER_CONNECTION" --skip-license \
  --admin-username bob --admin-password 'bob-long-password-99' --role User

BOB=$(curl -s -X POST http://127.0.0.1:8443/api/auth/login -H 'Content-Type: application/json' \
  -d '{"username":"bob","password":"bob-long-password-99","deviceFingerprint":"bob-pc"}' \
  | python3 -c 'import json,sys;print(json.load(sys.stdin)["sessionToken"])')

curl -s -H "X-Session-Token: $BOB" -H "X-Device-Fingerprint: bob-pc" \
  http://127.0.0.1:8443/api/admin/users
```

Expected — this is the system working:

```json
{"code":"AUTH-301","message":"This action requires the 'users.read' permission."}
```

### Works: audit log and its tamper evidence

```bash
curl -s "${AUTH[@]}" 'http://127.0.0.1:8443/api/admin/audit?limit=10'
curl -s -X POST "${AUTH[@]}" http://127.0.0.1:8443/api/admin/audit/verify
```

`verify` returns `"valid": true`. `checkpointsVerified` counts signed checkpoints proven
genuine; `checkpointsUnverifiable` counts any whose signing key this server no longer holds —
after a correct restore that must be `0`. Both are `0` on a new install, because a checkpoint
is only written every 1000 audit entries.

### Works: keys survive a restart

The single most important property to confirm, because failing it is silent:

```bash
docker compose restart server && sleep 10
docker compose logs server | grep 'was created'
```

**Expect no output.** Any "A new root key was created" or "A new audit signing key was
created" after the first start means the key store volume is not persisting, and every
message encrypted before the restart is already unreadable.

### Works: real-time chat hub responds

```bash
curl -s -X POST "http://127.0.0.1:8443/hubs/chat/negotiate?negotiateVersion=1" "${AUTH[@]}"
```

Returns a connection token and the available transports. Sending messages needs a SignalR
client — there is no shipped client, so this confirms the endpoint is live, not that you can
chat from a UI.

### Works: conversation listing, user directory, and file transfer

```bash
curl -s "${AUTH[@]}" http://127.0.0.1:8443/api/conversations      # → [] on a fresh install

curl -s "${AUTH[@]}" http://127.0.0.1:8443/api/users               # → other active users, minus you
curl -s "${AUTH[@]}" 'http://127.0.0.1:8443/api/users?q=ali'       # → filtered by username/display name

# File transfer needs an existing conversation id -- open one first (e.g. by having two users
# message each other over the chat hub), then:
curl -s -X POST "${AUTH[@]}" \
  -d '{"conversationId":"<id>","fileName":"test.txt","sizeBytes":4,
       "sha256PlaintextBase64":"<base64 sha256 of the 4 bytes>","contentType":"text/plain"}' \
  http://127.0.0.1:8443/api/files                                  # → 201 Created
```

### Works: self-service password change

```bash
curl -s -o /dev/null -w '%{http_code}\n' -X POST "${AUTH[@]}" \
  -d '{"currentPassword":"choose-a-long-password","newPassword":"an-even-longer-replacement"}' \
  http://127.0.0.1:8443/api/auth/change-password    # → 204; every session for this user is revoked, log in again
```

### Not built: everything below fails on purpose

```bash
curl -s -X POST "${AUTH[@]}" http://127.0.0.1:8443/api/admin/directory/sync
# → 502  AD-101 "the LDAPS provider is not yet implemented"
```

---

## Step 8 — Windows only: run the WPF apps

`Messenger.Client.Wpf` and `Messenger.Admin.Wpf` are complete applications written against
every route exercised in step 7, but WPF only builds and runs on Windows — nothing before this
step needed one. This step needs:

- A Windows 10 1809+ / 11 / Server 2019+ machine with the **.NET 8 SDK** and the
  **.NET Desktop Development** workload (installed via Visual Studio Installer, or
  `winget install Microsoft.DotNet.SDK.8` plus the workload from `dotnet workload`).
- The server from steps 1–6 reachable from that machine — either running on the same box, or
  reachable over the network at whatever host:port you publish `8443` on.

```powershell
git clone https://github.com/gurungsandex/messenger.git
cd messenger
dotnet build Messenger.sln

$env:MESSENGER_SERVER_URL = "https://localhost:8443"    # omit if the server is on this same machine
dotnet run --project src/Messenger.Client.Wpf
dotnet run --project src/Messenger.Admin.Wpf
```

Log in as the accounts from steps 4/5/7 (`admin` for the console, `alice`/`bob` for the
client). Confirm at minimum:

- Login, and — for an account seeded with `--role User` via the bootstrap tool, which is
  created without the must-change-password flag — a normal sign-in straight into the shell.
- The client's "start direct chat" search box returns real users from `GET /api/users`
  (added in the [fifth review](fifth-review.md)) rather than requiring a pasted id.
- A message sent from one client instance is received live by another logged in as the peer.
- A file attached in the client downloads byte-identical on the receiving side.
- In the admin console: create a user, rename a group, disable/re-enable a group, and confirm
  the audit log shows each action.

This is the one verification step in the whole project that cannot be done from this
repository's own environment — see the [fifth review](fifth-review.md) for exactly what
changed since the WPF apps were written, and report back what you find. A failure here is
useful information: it is the first time this code has been exercised by hand.

---

## Step 8a — macOS and Windows: run the Avalonia apps

Alongside the WPF apps above, this repository also ships three **Avalonia** apps that target
the same server, the same routes, and (for Client/Admin) the same `Messenger.Client.Core`
services and ViewModels as their WPF counterparts — but build and run on macOS as well as
Windows. There's also a brand-new **Owner** app, since the Owner tier previously had no UI at
all. All three build as part of `Messenger.CrossPlatform.slnf` and are covered by CI on Linux,
macOS, and Windows with `Avalonia.Headless` smoke tests (login, load main view) — but, like
the WPF apps, **none of them has been clicked through by a human on a real GUI yet**. If
you're the first to run one, that's useful information; report back what you find.

No separate SDK workload is needed — this is a plain `dotnet run` from the checkout you
already have:

```bash
# Point at the server from steps 1-6. Omit MESSENGER_SERVER_URL if the server is on this
# same machine and reachable at the default https://localhost:8443.
export MESSENGER_SERVER_URL=https://localhost:8443

dotnet run --project src/Messenger.Client.Avalonia
dotnet run --project src/Messenger.Admin.Avalonia
```

Log in with the same accounts as step 8 (`admin` for the console, `alice`/`bob` for the
client) and confirm the same checklist: login, live message delivery between two client
instances, byte-identical file transfer, and — in the admin app — user/group management with
the audit log reflecting each action.

The Owner tier has its own server process and its own default port and env var, since it is
separate vendor infrastructure rather than part of a customer deployment:

```bash
export MESSENGER_OWNER_SERVER_URL=https://localhost:8543   # default if unset

dotnet run --project src/Messenger.Owner.Avalonia
```

Log in with the account seeded via `OWNER_BOOTSTRAP_USERNAME`/`OWNER_BOOTSTRAP_PASSWORD` when
the Owner service first started. This app is intentionally minimal — a license list/issue/
revoke screen and a basic support-chat view against `SupportHub` — functional scope only, not
a polished product.

**Packaged, signed builds are not available yet.** CI's `package` job (see
`.github/workflows/ci.yml`) publishes self-contained builds of all three apps for `win-x64`,
`osx-x64`, and `osx-arm64` on every run and uploads them as workflow artifacts, but none of
that output is code-signed or notarized — none of the following secrets are configured in
this repository, and each publish is unsigned until they are:

| Secret | Needed for |
| --- | --- |
| `WINDOWS_CODE_SIGN_CERT` | Authenticode-signing the Windows `.exe` output (a `signtool` step in the `package` job is already wired up, gated on this secret being non-empty) |
| `APPLE_DEVELOPER_ID` | `codesign`-signing the macOS binaries (gated the same way) |
| Apple notarization credentials (app-specific password or API key, team ID) | `xcrun notarytool submit` after codesign, so Gatekeeper doesn't block the app on a Mac that didn't build it |

Until those are supplied, treat the artifacts from the `package` CI job as unsigned
developer builds: fine for the manual verification in this step, not for distributing outside
a team that already trusts an unsigned binary from this source.

---

## What is not finished

Three of these will bite you during evaluation. They are limitations of the product today,
not of this guide.

### Will affect you immediately

| Gap | What you see | Workaround |
| --- | --- | --- |
| **No first-admin provisioning** | A new install rejects every login, with nothing indicating why | The bootstrap tool in step 4 |
| **Users created via the API must change their password before anything else works** | `POST /api/admin/users` returns 201, then that user's first login returns `mustChangePassword: true` and every other route refuses them until it is cleared | Call `POST /api/auth/change-password` once, using the initial password as `currentPassword`. See step 7 |
| **WPF client and admin console are written but unverified** | Both apps compile (cross-targeted on Linux/macOS, natively on Windows) but have not been run by hand | See [step 8](#step-8-windows-only-run-the-wpf-apps) — needs a Windows machine |
| **Avalonia client, admin, and Owner apps build and pass headless smoke tests, but are also unverified by hand** | All three build and run via `dotnet run` on macOS and Windows, and pass `Avalonia.Headless` smoke tests in CI, but no human has clicked through any of them yet | See [step 8a](#step-8a-macos-and-windows-run-the-avalonia-apps) |

### Built and tested, but not reachable from Linux/macOS

| Gap | Status |
| --- | --- |
| **Hub rate limiting** | HTTP endpoints are rate limited; SignalR methods are not |

### Not implemented

| Gap | Status |
| --- | --- |
| **LDAPS / Active Directory** | The sync engine is complete and tested behind an interface; the wire binding needs a real domain controller. Returns `AD-101` |
| **Kerberos / NTLM SSO** | Local password auth only |
| **TPM / DPAPI-NG / HSM key store** | The shipped file-backed store is durable and correct but keeps the key in process memory. It is a development provider |
| **Windows Service host, MSI installers, code signing** | Not built. Linux container and systemd unit are the supported ways to run the server |

### Known issues carried forward

The three items below were originally recorded with reasoning in the
[fourth review](fourth-review.md) and are now fixed:

- ~~**Licence seat and session limits can be exceeded** by simultaneous requests — the checks
  count-then-write with no locking.~~ **Fixed.** `LicenseEnforcementService` now takes a
  `pg_advisory_xact_lock` before counting active sessions or active seats
  (`AuthoriseLoginAsync`, `EnsureSeatAvailableAsync`), and every call site keeps that lock held
  for the rest of its transaction until the row that consumes the slot — the new session or
  the newly-activated user — is actually written (`Program.cs`'s login endpoint,
  `AdminApi.cs`'s user-create and set-status routes). Covered by
  `Concurrent_logins_at_the_session_limit_admit_exactly_the_permitted_number` in
  `PostgresIntegrationTests.cs`.
- ~~**Session tokens are accepted in the `access_token` query string** by the hub, so they can
  land in reverse-proxy access logs.~~ **Fixed.** `ChatHub.AuthenticateAsync` no longer falls
  back to the query string; only the `X-Session-Token` header is accepted, which
  `Messenger.Client.Core.ChatHubClient` (used by every client in this repo) already sends on
  every transport. Covered by
  `Hub_negotiate_rejects_a_valid_token_offered_only_as_a_query_string` in
  `AdminApiTests.cs`.
- ~~**`/hubs/chat/negotiate` answers unauthenticated callers.** The connection is aborted at
  authentication, but the negotiate step itself is open and unmetered.~~ **Fixed.** A
  middleware ahead of the hub route in `Program.cs` now checks the session headers before
  negotiate is allowed to proceed, and the route carries the same `"login"` rate-limit policy
  as the login endpoint. Covered by `Hub_negotiate_requires_authentication_headers` and
  `Hub_negotiate_is_rate_limited` in `AdminApiTests.cs`.

### The deliberate design decision to be aware of

**An administrator with server access can read all message and file history.** This is not a
flaw — encryption is server-side with admin-recoverable keys, chosen so compliance archiving,
eDiscovery, and server-side malware scanning are possible. It is explicitly **not**
end-to-end encrypted. See [ADR-0002](adr/0002-encryption-model.md) and the
[threat model](threat-model.md#5-accepted-risks).

---

## Troubleshooting

| Symptom | Cause and fix |
| --- | --- |
| `/health/ready` never returns `Healthy` | The database is unreachable. `docker compose logs server \| grep -i error`. If migrations have not been applied, the server starts but role seeding fails |
| `SRV-102: 'KeyStore:Passphrase' is not configured` during `dotnet ef` | **Normal.** The tool has no server environment. Migrations still apply — check for `Done.` |
| Every login gives `LIC-101` | `VENDOR_PUBLIC_KEY` does not match the installed licence. Re-run step 4 and restart the server |
| Every login gives `LIC-108` | No licence installed. Run the bootstrap tool without `--skip-license` |
| Every route except login and change-password gives `AUTH-106` | The session belongs to an account flagged must-change-password (true for every account created via `POST /api/admin/users`). Login itself still succeeds and returns `"mustChangePassword": true` — call `POST /api/auth/change-password` with the initial password as `currentPassword` before doing anything else, then log in again |
| Admin call gives `AUTH-205` | Missing, expired, or mismatched session. Both headers are required and the device fingerprint must match the login. Sessions idle out after 15 minutes |
| Admin call gives `AUTH-301` | Authenticated but not permitted. Expected for non-admin accounts |
| `dotnet ef` cannot connect | The setup overlay is not applied, or a local PostgreSQL is occupying 5432 |
| Server logs "A new root key was created" on every start | The key store volume is not persisting. **Stop and fix this** — data encrypted before each restart is already unrecoverable |

Full catalogue with causes and remediation: [error codes](error-codes.md).

---

## Removing it

```bash
docker compose down -v     # -v also deletes the volumes
```

`-v` destroys the key store. On a real deployment that makes every message and file
permanently unreadable, whatever your database backups say.

---

## Where to go next

| If you want to | Read |
| --- | --- |
| Deploy for real — TLS, backups, hardening | [Deployment guide](deployment.md) |
| Understand the design | [Architecture](architecture.md) · [ADRs](adr/) |
| Know what was reviewed and fixed | [Fifth review](fifth-review.md) and the four before it |
| Look up an error code | [Error codes](error-codes.md) |
| Run day-to-day operations | [Admin quick reference](quick-reference-admin.md) |
