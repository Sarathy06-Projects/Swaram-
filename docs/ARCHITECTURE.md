# Architecture

## Intended production topology

```text
Svaram WPF client
  ├─ Local microphone capture; no upload before Stop
  ├─ Authenticated HTTPS requests to the API
  └─ Direct upload of completed audio using a short-lived Deepgram token
          │
          ▼
Next.js Route Handlers on Vercel
  ├─ Neon Managed Better Auth token verification
  ├─ Atomic usage reservation and reconciliation
  └─ Deepgram temporary-token creation (master key stays server-side)
          │
          ├── Neon PostgreSQL (pooled runtime URL; direct migration URL)
          └── Deepgram prerecorded transcription
```

WAV data must not transit a Vercel request body by default. The preferred design is local capture followed by server authorization and a short-lived provider token, then direct upload to Deepgram only after the user stops recording. A token lifetime or provider quota is not a substitute for application-side authorization and usage accounting.

## Current scaffold

The WPF client currently records WAV locally through NAudio. It does not upload or transcribe. The backend currently exposes only a database health check. Prisma models capture the planned data ownership, but no authentication, billing, usage, or transcription routes are enabled. These missing controls are intentional: exposing a Deepgram token endpoint before auth and atomic quota enforcement would be unsafe.

## Implementation boundaries

- Desktop audio code depends on `Svaram.Core`; UI must not depend on Deepgram response types.
- Backend is the only tier allowed to read `DEEPGRAM_API_KEY` or access the database.
- Neon Managed Better Auth owns identity and sessions. App-owned records use an external auth subject; do not copy password hashes into the app schema.
- Transcript history is optional and is represented separately from transcription sessions.
- Store audio in a per-user local application directory and delete it only after successful processing or explicit cancellation/cleanup policy is implemented.
