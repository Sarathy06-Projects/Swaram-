# Security notes

## Implemented safeguards

- No application secrets are committed.
- `.env*` files are ignored, with only `.env.example` allowed.
- The desktop scaffold contains no Deepgram key or backend database credentials.
- The current health endpoint returns generic failure states rather than connection errors.
- Cancelled local recordings are removed.

## Required before production

- Configure Neon Managed Better Auth; verify session/JWT issuer and audience and protect every private route.
- Add authorization, rate limits, request validation, replay protection, idempotency, and atomic quota reservation/reconciliation.
- Keep the permanent Deepgram API key only in Vercel server environment variables. Mint short-lived tokens only after authorization.
- Confirm Deepgram token scope/permissions for prerecorded `/v1/listen` uploads using current provider documentation.
- Validate audio format, duration and actual provider usage; never trust client-reported duration.
- Protect local audio files with user-only ACLs, define cleanup/retry retention, and avoid logging audio/transcript/token data.
- Add account deletion, data-retention controls, dependency scanning, and a production security review.

Do not deploy the current backend as a public transcription service: only the health route exists, and no transcription route is safe or implemented.
