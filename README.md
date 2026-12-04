# Svaram

Svaram is a Windows voice-typing application with a serverless Next.js backend.

## Current implementation

- .NET 10 WPF desktop client with a floating recording bubble, system tray, and `Ctrl+Shift+Space` shortcut.
- Local WAV recording; audio is not uploaded until the user stops and requests transcription.
- Neon Managed Auth sign-in/sign-up UI and server-protected profile, usage, and transcription routes.
- Deepgram temporary-token authorization and direct prerecorded upload using Nova-3 multilingual settings.
- Server-side quota reservations/reconciliation and Razorpay subscription endpoints.

The Windows app currently has no payment UI. Local recording works without cloud configuration; sign-in and transcription require the backend environment described in [deployment documentation](./docs/DEPLOYMENT.md). The backend is deployed at https://svaram-backend.vercel.app, and its health endpoint reports the database as available. `DEEPGRAM_API_KEY` is configured in Vercel, but live sign-in and transcription have not been verified.

Deepgram temporary grants are not scoped to one app session. See the quota/security limitation in [API contracts](./docs/API_CONTRACTS.md) before treating usage limits as abuse-proof.

## Quick start

Requirements: Windows, .NET 10 SDK, Node.js 24+, and npm.

```powershell
dotnet build .\Svaram.slnx -c Release
dotnet test .\Svaram.slnx -c Release
dotnet run --project .\desktop\Svaram.Desktop\Svaram.Desktop.csproj
```

For the local API:

```powershell
Set-Location .\backend
npm ci
npm run dev
```

The backend requires server-only configuration. Copy `backend\.env.example` to a local environment file and fill it with development credentials; never commit environment files or embed provider secrets in the desktop app.

## Deploy and release

See [deployment setup](./docs/DEPLOYMENT.md), [API contracts](./docs/API_CONTRACTS.md), and [build instructions](./docs/BUILD.md). Production is not considered ready until credentials are configured, migrations are applied, provider flows are tested, and the installer is signed.
