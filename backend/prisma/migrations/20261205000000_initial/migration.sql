-- CreateEnum
CREATE TYPE "AccountStatus" AS ENUM ('ACTIVE', 'SUSPENDED', 'DELETED');

-- CreateEnum
CREATE TYPE "PlanCode" AS ENUM ('FREE', 'PLUS', 'PRO', 'POWER');

-- CreateEnum
CREATE TYPE "SubscriptionStatus" AS ENUM ('PENDING', 'ACTIVE', 'CANCELED', 'EXPIRED', 'PAST_DUE', 'TRIALING');

-- CreateEnum
CREATE TYPE "TranscriptionStatus" AS ENUM ('RESERVED', 'UPLOADING', 'PROCESSING', 'COMPLETED', 'FAILED', 'CANCELED');

-- CreateEnum
CREATE TYPE "UsageEntryType" AS ENUM ('RESERVATION', 'CHARGE', 'RELEASE', 'REFUND');

-- CreateTable
CREATE TABLE "User" (
    "id" UUID NOT NULL,
    "authSubject" TEXT NOT NULL,
    "email" TEXT NOT NULL,
    "status" "AccountStatus" NOT NULL DEFAULT 'ACTIVE',
    "createdAt" TIMESTAMP(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updatedAt" TIMESTAMP(3) NOT NULL,

    CONSTRAINT "User_pkey" PRIMARY KEY ("id")
);

-- CreateTable
CREATE TABLE "Plan" (
    "id" UUID NOT NULL,
    "code" "PlanCode" NOT NULL,
    "name" TEXT NOT NULL,
    "monthlyPriceMinor" INTEGER NOT NULL,
    "currency" VARCHAR(3) NOT NULL DEFAULT 'INR',
    "includedMinutes" INTEGER NOT NULL,
    "maximumRecordingSeconds" INTEGER NOT NULL,
    "active" BOOLEAN NOT NULL DEFAULT true,
    "createdAt" TIMESTAMP(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updatedAt" TIMESTAMP(3) NOT NULL,

    CONSTRAINT "Plan_pkey" PRIMARY KEY ("id")
);

-- CreateTable
CREATE TABLE "Subscription" (
    "id" UUID NOT NULL,
    "userId" UUID NOT NULL,
    "planId" UUID NOT NULL,
    "status" "SubscriptionStatus" NOT NULL DEFAULT 'ACTIVE',
    "periodStart" TIMESTAMP(3) NOT NULL,
    "periodEnd" TIMESTAMP(3) NOT NULL,
    "renewalAt" TIMESTAMP(3),
    "billingProvider" TEXT,
    "providerSubscriptionId" TEXT,
    "createdAt" TIMESTAMP(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "updatedAt" TIMESTAMP(3) NOT NULL,

    CONSTRAINT "Subscription_pkey" PRIMARY KEY ("id")
);

-- CreateTable
CREATE TABLE "UserSettings" (
    "userId" UUID NOT NULL,
    "preferredLanguage" TEXT,
    "microphoneDeviceId" TEXT,
    "keyboardShortcuts" JSONB,
    "theme" TEXT NOT NULL DEFAULT 'system',
    "instantInsertion" BOOLEAN NOT NULL DEFAULT false,
    "historyRetentionDays" INTEGER,
    "historyEnabled" BOOLEAN NOT NULL DEFAULT false,
    "updatedAt" TIMESTAMP(3) NOT NULL,

    CONSTRAINT "UserSettings_pkey" PRIMARY KEY ("userId")
);

-- CreateTable
CREATE TABLE "TranscriptionSession" (
    "id" UUID NOT NULL,
    "userId" UUID NOT NULL,
    "subscriptionId" UUID,
    "status" "TranscriptionStatus" NOT NULL DEFAULT 'RESERVED',
    "provider" TEXT NOT NULL DEFAULT 'deepgram',
    "model" TEXT NOT NULL DEFAULT 'nova-3',
    "idempotencyKey" TEXT NOT NULL,
    "requestedAudioSeconds" INTEGER,
    "actualAudioSeconds" INTEGER,
    "reservedMinutes" DECIMAL(10,4) NOT NULL DEFAULT 0,
    "chargedMinutes" DECIMAL(10,4) NOT NULL DEFAULT 0,
    "providerRequestId" TEXT,
    "failureCode" TEXT,
    "createdAt" TIMESTAMP(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "completedAt" TIMESTAMP(3),

    CONSTRAINT "TranscriptionSession_pkey" PRIMARY KEY ("id")
);

-- CreateTable
CREATE TABLE "UsageLedger" (
    "id" UUID NOT NULL,
    "userId" UUID NOT NULL,
    "sessionId" UUID NOT NULL,
    "type" "UsageEntryType" NOT NULL,
    "minutes" DECIMAL(10,4) NOT NULL,
    "billingPeriodStart" TIMESTAMP(3) NOT NULL,
    "createdAt" TIMESTAMP(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT "UsageLedger_pkey" PRIMARY KEY ("id")
);

-- CreateTable
CREATE TABLE "TranscriptionHistory" (
    "id" UUID NOT NULL,
    "userId" UUID NOT NULL,
    "sessionId" UUID NOT NULL,
    "transcript" TEXT NOT NULL,
    "detectedLanguage" TEXT,
    "durationSeconds" INTEGER NOT NULL,
    "createdAt" TIMESTAMP(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT "TranscriptionHistory_pkey" PRIMARY KEY ("id")
);

-- CreateTable
CREATE TABLE "BillingEvent" (
    "id" UUID NOT NULL,
    "provider" TEXT NOT NULL,
    "providerEventId" TEXT NOT NULL,
    "eventType" TEXT NOT NULL,
    "processedAt" TIMESTAMP(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT "BillingEvent_pkey" PRIMARY KEY ("id")
);

-- CreateIndex
CREATE UNIQUE INDEX "User_authSubject_key" ON "User"("authSubject");

-- CreateIndex
CREATE UNIQUE INDEX "User_email_key" ON "User"("email");

-- CreateIndex
CREATE INDEX "User_status_createdAt_idx" ON "User"("status", "createdAt");

-- CreateIndex
CREATE UNIQUE INDEX "Plan_code_key" ON "Plan"("code");

-- CreateIndex
CREATE INDEX "Plan_active_code_idx" ON "Plan"("active", "code");

-- CreateIndex
CREATE UNIQUE INDEX "Subscription_providerSubscriptionId_key" ON "Subscription"("providerSubscriptionId");

-- CreateIndex
CREATE INDEX "Subscription_userId_status_periodEnd_idx" ON "Subscription"("userId", "status", "periodEnd");

-- CreateIndex
CREATE UNIQUE INDEX "TranscriptionSession_providerRequestId_key" ON "TranscriptionSession"("providerRequestId");

-- CreateIndex
CREATE INDEX "TranscriptionSession_userId_createdAt_idx" ON "TranscriptionSession"("userId", "createdAt");

-- CreateIndex
CREATE INDEX "TranscriptionSession_status_createdAt_idx" ON "TranscriptionSession"("status", "createdAt");

-- CreateIndex
CREATE UNIQUE INDEX "TranscriptionSession_userId_idempotencyKey_key" ON "TranscriptionSession"("userId", "idempotencyKey");

-- CreateIndex
CREATE INDEX "UsageLedger_userId_billingPeriodStart_createdAt_idx" ON "UsageLedger"("userId", "billingPeriodStart", "createdAt");

-- CreateIndex
CREATE INDEX "UsageLedger_sessionId_type_idx" ON "UsageLedger"("sessionId", "type");

-- CreateIndex
CREATE UNIQUE INDEX "TranscriptionHistory_sessionId_key" ON "TranscriptionHistory"("sessionId");

-- CreateIndex
CREATE UNIQUE INDEX "UsageLedger_sessionId_type_key" ON "UsageLedger"("sessionId", "type");

-- CreateIndex
CREATE UNIQUE INDEX "BillingEvent_providerEventId_key" ON "BillingEvent"("providerEventId");

-- CreateIndex
CREATE INDEX "TranscriptionHistory_userId_createdAt_idx" ON "TranscriptionHistory"("userId", "createdAt");

-- AddForeignKey
ALTER TABLE "Subscription" ADD CONSTRAINT "Subscription_userId_fkey" FOREIGN KEY ("userId") REFERENCES "User"("id") ON DELETE CASCADE ON UPDATE CASCADE;

-- AddForeignKey
ALTER TABLE "Subscription" ADD CONSTRAINT "Subscription_planId_fkey" FOREIGN KEY ("planId") REFERENCES "Plan"("id") ON DELETE RESTRICT ON UPDATE CASCADE;

-- AddForeignKey
ALTER TABLE "UserSettings" ADD CONSTRAINT "UserSettings_userId_fkey" FOREIGN KEY ("userId") REFERENCES "User"("id") ON DELETE CASCADE ON UPDATE CASCADE;

-- AddForeignKey
ALTER TABLE "TranscriptionSession" ADD CONSTRAINT "TranscriptionSession_userId_fkey" FOREIGN KEY ("userId") REFERENCES "User"("id") ON DELETE CASCADE ON UPDATE CASCADE;

-- AddForeignKey
ALTER TABLE "TranscriptionSession" ADD CONSTRAINT "TranscriptionSession_subscriptionId_fkey" FOREIGN KEY ("subscriptionId") REFERENCES "Subscription"("id") ON DELETE SET NULL ON UPDATE CASCADE;

-- AddForeignKey
ALTER TABLE "UsageLedger" ADD CONSTRAINT "UsageLedger_userId_fkey" FOREIGN KEY ("userId") REFERENCES "User"("id") ON DELETE CASCADE ON UPDATE CASCADE;

-- AddForeignKey
ALTER TABLE "UsageLedger" ADD CONSTRAINT "UsageLedger_sessionId_fkey" FOREIGN KEY ("sessionId") REFERENCES "TranscriptionSession"("id") ON DELETE CASCADE ON UPDATE CASCADE;

-- AddForeignKey
ALTER TABLE "TranscriptionHistory" ADD CONSTRAINT "TranscriptionHistory_userId_fkey" FOREIGN KEY ("userId") REFERENCES "User"("id") ON DELETE CASCADE ON UPDATE CASCADE;

-- AddForeignKey
ALTER TABLE "TranscriptionHistory" ADD CONSTRAINT "TranscriptionHistory_sessionId_fkey" FOREIGN KEY ("sessionId") REFERENCES "TranscriptionSession"("id") ON DELETE CASCADE ON UPDATE CASCADE;

-- Seed server-owned launch entitlements. Prices are minor currency units.
INSERT INTO "Plan" ("id", "code", "name", "monthlyPriceMinor", "currency", "includedMinutes", "maximumRecordingSeconds", "active", "createdAt", "updatedAt")
VALUES
    (gen_random_uuid(), 'FREE', 'Free', 0, 'INR', 30, 300, true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    (gen_random_uuid(), 'PLUS', 'Plus', 19900, 'INR', 120, 300, true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    (gen_random_uuid(), 'PRO', 'Pro', 39900, 'INR', 300, 600, true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
    (gen_random_uuid(), 'POWER', 'Power', 79900, 'INR', 700, 900, true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP);
