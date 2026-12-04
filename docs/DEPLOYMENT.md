# Deployment and release checklist

The existing Neon `Swaram` project and Vercel `svaram-backend` project are linked. The production backend is deployed at https://svaram-backend.vercel.app (2026-12-05); `/api/health` reports both the API and database as healthy. The initial Prisma migration was tested on a temporary Neon branch and applied to production. The previously exposed `neondb_owner` password was reset; the app uses a separate scoped role. `DEEPGRAM_API_KEY` is configured in Vercel Production, but live sign-in and transcription have not been verified. Paid checkout is not enabled, and the installer is unsigned.

## Required environment variables

Configure these on the server in Vercel. Never place database credentials, the permanent Deepgram key, or Razorpay secrets in the desktop executable or a `NEXT_PUBLIC_*` variable.

| Variable | Required for | Value |
| --- | --- | --- |
| `DATABASE_URL` | Backend runtime | Neon pooled PostgreSQL connection string for the selected branch. |
| `DIRECT_DATABASE_URL` | Prisma migrations | Neon direct (non-pooled) connection string for that branch. |
| `NEON_AUTH_BASE_URL` | Authentication | Neon Managed Auth URL for the same branch. |
| `NEON_AUTH_COOKIE_SECRET` | Auth proxy | Random secret of at least 32 characters. |
| `DEEPGRAM_API_KEY` | Transcription authorization | Permanent Deepgram API key; server-side only. |
| `NEON_AUTH_JWKS_URL` | Optional auth override | JWKS URL. Defaults to `/.well-known/jwks.json` under the Auth URL. |
| `RAZORPAY_KEY_ID` | Paid checkout | Razorpay key ID. |
| `RAZORPAY_KEY_SECRET` | Paid checkout | Razorpay API secret. |
| `RAZORPAY_WEBHOOK_SECRET` | Subscription updates | Secret configured for the Razorpay webhook. |
| `RAZORPAY_PLUS_PLAN_ID` | Plus checkout | Pre-created monthly Razorpay plan ID. |
| `RAZORPAY_PRO_PLAN_ID` | Pro checkout | Pre-created monthly Razorpay plan ID. |
| `RAZORPAY_POWER_PLAN_ID` | Power checkout | Pre-created monthly Razorpay plan ID. |

The desktop accepts `SVARAM_API_BASE_URL` as a per-user/machine environment variable; it must be HTTPS except for localhost development. Debug builds default to `http://localhost:3000`; Release builds default to `https://svaram-backend.vercel.app`. Set the variable only when targeting another API origin.

## Neon setup

1. Rotate any credentials previously pasted into chat before configuring a project. The production `neondb_owner` password previously shared for this project was reset on 2026-12-05; update any other consumers of that old connection string.
2. Select an existing Neon project in an AWS region; Neon Managed Auth is not available in all regions and cannot be enabled with IP Allow or Private Networking.
3. Configure the pooled runtime connection in `DATABASE_URL`, and the direct migration connection in `DIRECT_DATABASE_URL`.
4. Configure Neon Managed Auth for the matching branch (`backend/neon.ts` declares `auth: true`); add local, preview, and production app origins to the Auth trusted-domain allowlist.
5. Apply `backend/prisma` migrations to a development branch first, then to the intended production branch using the direct URL.
6. Configure production SMTP and any OAuth provider credentials needed for production sign-in. Test signup, signin, signout, session restoration, and protected routes.

## Vercel setup

1. The `svaram-backend` Vercel project is connected to this GitHub repository with Git Root Directory `backend`; `backend/vercel.json` sets the Next.js framework, `npm ci`, and Prisma generation plus the production build.
2. Production has encrypted `DATABASE_URL`, `DIRECT_DATABASE_URL`, `NEON_AUTH_COOKIE_SECRET`, and `DEEPGRAM_API_KEY` values, plus `NEON_AUTH_BASE_URL` and `NEON_AUTH_JWKS_URL`. Keep the permanent Deepgram key server-side. Razorpay variables are intentionally absent while payment UI is disabled.
3. The initial Prisma migration was tested on a short-lived production clone and applied to the production branch on 2026-12-05. For future migrations, run `npm run db:generate` and `npm run db:migrate` against the intended database.
4. Configure Neon Auth trusted domains for every app origin used for sign-in.
5. Set Razorpay's webhook URL to `/api/billing/webhook`, configure its signing secret, and subscribe to activation, charge, cancellation, and halt events.
6. Verify deployment health and all protected routes before enabling paid plans. The current production deployment is Ready and `/api/health` returns `status: ok` and `database: ok`; authenticated and provider-backed flows still require live tests.

## Deepgram setup

1. The permanent Deepgram API key is configured as Vercel's `DEEPGRAM_API_KEY`; keep it server-side and never put it in the desktop app.
2. Verify grant availability and prerecorded upload behavior using a non-production account.
3. Test English, Tamil-English, and Hindi recordings, 401 token refresh, retries, provider failures, and server-side usage reconciliation.
4. Note the security limitation documented in [API_CONTRACTS.md](./API_CONTRACTS.md): the short-lived grant is not restricted to one app session.

## Windows build, installer, and updates

1. Install the .NET 10 SDK and Inno Setup 6 on a Windows build machine.
2. From the repository root, publish the self-contained x64 desktop app:

   ```powershell
   dotnet publish .\desktop\Svaram.Desktop\Svaram.Desktop.csproj -c Release -r win-x64 --self-contained true
   ```

3. Release builds use the production API by default. Set `SVARAM_API_BASE_URL` only when intentionally targeting another HTTPS API origin.
4. Compile `installer\Svaram.iss` with Inno Setup Compiler (`iscc .\installer\Svaram.iss`).
5. Sign the installer and binaries with the organization's code-signing certificate before distribution.
6. Releases are versioned in `Svaram.Desktop.csproj`; the current version is `0.2.5`. There is no auto-update service yet. Updates currently require users to install a newer signed installer.
7. Test a clean install, upgrade, uninstall, multi-monitor positioning, global shortcut, text insertion, and clipboard restoration on supported Windows systems.

The `0.2.0` installer was smoke-tested in an isolated temporary directory: install, app startup, and uninstall succeeded. The `0.2.1` offline-demo installer was compiled, installed over the existing per-user install, and launched. Version `0.2.2` restores sign-in and transcription controls. Version `0.2.3` adds visible labels and accessibility names to the account fields. Version `0.2.4` defaults Release builds to the production API instead of localhost. Version `0.2.5` retrieves access tokens from the Managed Better Auth token endpoint; its installer is unsigned and has not been installed or run. No signed release or update channel exists.

## Current validation and remaining release gates

- Local backend unit tests, lint, typecheck, and Next.js production build pass.
- Local .NET Release build and the existing desktop test suite pass.
- The production Prisma migration was tested on a temporary Neon branch, applied to production, and verified up to date.
- The Vercel production deployment built successfully and its health endpoint reports the database as healthy. No live Neon Auth, Deepgram upload/transcription, Tamil-English quality, or Razorpay checkout/webhook test has been run.
- Local Vercel packaging previously failed on Windows while creating symlinks (`EPERM`); the remote Vercel production build and deployment succeeded.
- No manual UI testing has been done in Notepad, Word, Chrome, Edge, WhatsApp, Telegram, Discord, or VS Code.
- Installer upgrade testing, signing, production monitoring, privacy retention review, and abuse-proof quota design remain release gates.
