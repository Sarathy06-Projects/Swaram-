# Svaram backend

Next.js serverless API for Neon Managed Auth, Deepgram authorization, usage accounting, and Razorpay subscription webhooks.

## Local development

```powershell
npm ci
Copy-Item .env.example .env.local
npm run db:generate
npm run dev
```

Fill `.env.local` with development-only values before using authenticated/database routes. Keep it out of source control. Required variables and migration guidance are in [../docs/DEPLOYMENT.md](../docs/DEPLOYMENT.md).

## Validation

```powershell
npm run test
npm run lint
npm run typecheck
npm run build
npm run db:validate
```

The Vercel project uses this directory as its deployment root and `vercel.json` builds Prisma Client before the Next.js app. Apply Prisma migrations as an explicit release step with `DIRECT_DATABASE_URL`; do not run migrations against a pooled connection.
