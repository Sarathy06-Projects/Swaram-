# Database schema

`backend/prisma/schema.prisma` contains the initial PostgreSQL model for:

- `User`: app profile keyed to an external Neon Auth subject.
- `Plan` and `Subscription`: server-owned entitlements and billing state.
- `UserSettings`: theme, language, microphone, shortcut, and history preferences.
- `TranscriptionSession`: idempotent provider session and reservation/reconciliation state.
- `UsageLedger`: auditable reservation, charge, release, and refund entries.
- `TranscriptionHistory`: separate, opt-in transcript storage.

The schema is not yet a production billing implementation. Reservation limits must be enforced inside database transactions using a server-derived billing period and user identity; never decrement a client-side counter. Transcript retention and account deletion policies must be implemented in route/service code before launch.

Use `DATABASE_URL` (pooled) for application traffic and `DIRECT_DATABASE_URL` for Prisma migrations. A migration is generated from the schema and is included in `prisma/migrations/`; apply it only after configuring a development Neon branch.
