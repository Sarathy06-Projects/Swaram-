# Build

## Windows desktop

Install the .NET 10 SDK on Windows. From the repository root:

```powershell
dotnet restore .\Svaram.slnx
dotnet build .\Svaram.slnx -c Release
dotnet test .\Svaram.slnx -c Release
dotnet run --project .\desktop\Svaram.Desktop\Svaram.Desktop.csproj
```

The WPF client targets `net10.0-windows`. It supports local recording and authenticated cloud transcription; auth and transcription require configured Neon/Vercel/Deepgram credentials. Payment UI remains unavailable. A development build can be started as above. Installer instructions are in [DEPLOYMENT.md](./DEPLOYMENT.md).

## Backend

Install Node.js 24+ and npm. From `backend`:

```powershell
npm ci
npm run lint
npm run typecheck
npm run build
```

For database work, copy `.env.example` to `.env.local`, fill in Neon URLs, and run `npm run db:generate` and `npm run db:validate`.
