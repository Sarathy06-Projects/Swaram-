# API contracts

The backend is a Next.js serverless application. Protected routes require a Neon Managed Auth bearer JWT; user identity and subscription/usage decisions are derived server-side.

## Health and authentication

| Method and route | Behavior |
| --- | --- |
| `GET /api/health` | `200` when the database answers `SELECT 1`; `503` when database configuration or access is unavailable. |
| `/api/auth/[...path]` | Proxies Neon Managed Auth endpoints through `@neon/auth/next/server`. Configure the matching branch's Auth URL and cookie secret. |
| `GET /api/user/profile` | Returns the authenticated user's profile, creating the application-side user record when needed. |

## Subscription and usage

| Method and route | Behavior |
| --- | --- |
| `GET /api/subscription/current` | Returns current backend subscription and plan details. |
| `GET /api/subscription/entitlements` | Returns plan allowance and maximum recording duration. |
| `GET /api/usage/summary` | Returns current-period usage and remaining allowance. |
| `GET /api/usage/history` | Returns the user's usage history. |
| `POST /api/billing/checkout` | Starts a Razorpay subscription for `PLUS`, `PRO`, or `POWER` when configured. |
| `POST /api/billing/webhook` | Verifies Razorpay signatures and processes subscription events idempotently. |

## Transcription

| Method and route | Behavior |
| --- | --- |
| `POST /api/transcription/authorize` | Requires a valid user JWT, an integer `requestedSeconds` between 1 and 900, and a UUID `Idempotency-Key`. Reserves plan allowance and returns a short-lived Deepgram grant plus the session ID and provider parameters. |
| `POST /api/transcription/complete` | Verifies session ownership, reconciles actual audio duration, charges usage once, releases the unused reservation, and saves history only when enabled in user settings. |
| `POST /api/transcription/failure` | Verifies session ownership and releases unused reserved usage idempotently. |

The desktop uploads audio only after Stop, directly to Deepgram's prerecorded `/v1/listen` endpoint using the short-lived bearer grant. This implementation uses Nova-3, `language=multi`, smart formatting, and punctuation. The permanent Deepgram key remains server-side.

Deepgram grants are not scoped to a single app session. A client with a grant could misuse it before expiry, so the server enforces reservations and reconciles usage but cannot guarantee a malicious client cannot exceed its intended provider usage. This limitation must be addressed before treating quotas as an abuse-proof billing boundary.

The route list describes implemented code, not verified production integrations. External auth, database, transcription, and billing calls have not been tested with production credentials.
