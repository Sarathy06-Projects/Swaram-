import {
  Prisma,
  SubscriptionStatus,
  TranscriptionStatus,
  UsageEntryType,
} from "@prisma/client";
import { getPrismaClient } from "@/lib/prisma";
import { assertReservationAvailable } from "@/lib/usage";
import { ApiError } from "@/lib/http";

const activeSubscriptionStatuses: SubscriptionStatus[] = ["ACTIVE", "TRIALING"];
const openSessionStatuses: TranscriptionStatus[] = ["RESERVED", "UPLOADING", "PROCESSING"];

function periodStartAtUtcMonth(date: Date): Date {
  return new Date(Date.UTC(date.getUTCFullYear(), date.getUTCMonth(), 1));
}

export async function reserveTranscription(
  authSubject: string,
  email: string,
  idempotencyKey: string,
  requestedSeconds: number,
): Promise<{ sessionId: string; maximumSeconds: number }> {
  const prisma = getPrismaClient();
  for (let attempt = 0; attempt < 3; attempt += 1) {
    try {
      return await prisma.$transaction(
        async (tx) => {
          const user = await tx.user.upsert({
            where: { authSubject },
            update: { email },
            create: { authSubject, email },
            select: { id: true, status: true },
          });
          if (user.status !== "ACTIVE") {
            throw new ApiError("This account is not active.", 403);
          }

          const existing = await tx.transcriptionSession.findUnique({
            where: { userId_idempotencyKey: { userId: user.id, idempotencyKey } },
            select: { id: true, status: true, subscriptionId: true, reservedMinutes: true },
          });
          if (existing) {
            if (existing.status !== "RESERVED") {
              throw new ApiError("This request key has already been used.", 409);
            }
            const subscription = existing.subscriptionId
              ? await tx.subscription.findUnique({
                  where: { id: existing.subscriptionId },
                  include: { plan: true },
                })
              : null;
            if (!subscription) {
              throw new ApiError("The reserved plan is no longer available.", 409);
            }
            return { sessionId: existing.id, maximumSeconds: subscription.plan.maximumRecordingSeconds };
          }

          const now = new Date();
          let subscription = await tx.subscription.findFirst({
            where: {
              userId: user.id,
              status: { in: activeSubscriptionStatuses },
              periodStart: { lte: now },
              periodEnd: { gt: now },
            },
            include: { plan: true },
            orderBy: { periodEnd: "desc" },
          });

          if (!subscription) {
            const freePlan = await tx.plan.findUnique({ where: { code: "FREE" } });
            if (!freePlan || !freePlan.active) {
              throw new ApiError("The free plan is not configured.", 503);
            }
            subscription = await tx.subscription.create({
              data: {
                userId: user.id,
                planId: freePlan.id,
                status: "ACTIVE",
                periodStart: periodStartAtUtcMonth(now),
                periodEnd: new Date(Date.UTC(now.getUTCFullYear(), now.getUTCMonth() + 1, 1)),
              },
              include: { plan: true },
            });
          }

          if (requestedSeconds > subscription.plan.maximumRecordingSeconds) {
            throw new ApiError(
              `This plan allows recordings up to ${subscription.plan.maximumRecordingSeconds} seconds.`,
              403,
            );
          }

          const openSession = await tx.transcriptionSession.findFirst({
            where: { userId: user.id, status: { in: openSessionStatuses } },
            select: { id: true },
          });
          if (openSession) {
            throw new ApiError("Finish or cancel the active transcription before starting another.", 409);
          }

          const billingPeriodStart = periodStartAtUtcMonth(subscription.periodStart);
          const ledger = await tx.usageLedger.groupBy({
            by: ["type"],
            where: {
              userId: user.id,
              billingPeriodStart,
            },
            _sum: { minutes: true },
          });
          const totals = {
            allowanceMinutes: subscription.plan.includedMinutes,
            chargedMinutes: Number(
              ledger.find((row) => row.type === "CHARGE")?._sum.minutes ?? 0,
            ) - Number(ledger.find((row) => row.type === "REFUND")?._sum.minutes ?? 0),
            reservedMinutes: Number(
              ledger.find((row) => row.type === "RESERVATION")?._sum.minutes ?? 0,
            ) - Number(ledger.find((row) => row.type === "RELEASE")?._sum.minutes ?? 0),
          };

          const reservationMinutes = subscription.plan.maximumRecordingSeconds / 60;
          assertReservationAvailable(totals, reservationMinutes);

          const session = await tx.transcriptionSession.create({
            data: {
              userId: user.id,
              subscriptionId: subscription.id,
              idempotencyKey,
              requestedAudioSeconds: requestedSeconds,
              reservedMinutes: new Prisma.Decimal(reservationMinutes),
            },
            select: { id: true },
          });
          await tx.usageLedger.create({
            data: {
              userId: user.id,
              sessionId: session.id,
              type: UsageEntryType.RESERVATION,
              minutes: new Prisma.Decimal(reservationMinutes),
              billingPeriodStart,
            },
          });

          return {
            sessionId: session.id,
            maximumSeconds: subscription.plan.maximumRecordingSeconds,
          };
        },
        { isolationLevel: Prisma.TransactionIsolationLevel.Serializable },
      );
    } catch (error) {
      if (error instanceof ApiError) {
        throw error;
      }
      if (
        error instanceof Prisma.PrismaClientKnownRequestError &&
        error.code === "P2034" &&
        attempt < 2
      ) {
        continue;
      }
      throw error;
    }
  }
  throw new ApiError("Could not reserve transcription usage. Please retry.", 503);
}

export async function reconcileTranscription(
  authSubject: string,
  sessionId: string,
  providerRequestId: string,
  actualSeconds: number,
  transcript: string,
): Promise<{ duplicate: boolean; historySaved: boolean }> {
  const prisma = getPrismaClient();
  return prisma.$transaction(async (tx) => {
    const user = await tx.user.findUnique({
      where: { authSubject },
      select: { id: true },
    });
    if (!user) {
      throw new ApiError("The account was not found.", 404);
    }

    const session = await tx.transcriptionSession.findFirst({
      where: { id: sessionId, userId: user.id },
      include: { subscription: { include: { plan: true } } },
    });
    if (!session) {
      throw new ApiError("The transcription session was not found.", 404);
    }
    if (session.status === "COMPLETED") {
      return { duplicate: true, historySaved: false };
    }
    if (!["RESERVED", "UPLOADING", "PROCESSING"].includes(session.status)) {
      throw new ApiError("This transcription session is not completable.", 409);
    }
    if (
      !Number.isInteger(actualSeconds) ||
      actualSeconds <= 0 ||
      actualSeconds > (session.subscription?.plan.maximumRecordingSeconds ?? 0)
    ) {
      throw new ApiError("The provider-reported audio duration is invalid for this plan.", 400);
    }

    const reserved = Number(session.reservedMinutes);
    const charged = actualSeconds / 60;
    const billingPeriodStart = periodStartAtUtcMonth(session.subscription?.periodStart ?? session.createdAt);
    await tx.transcriptionSession.update({
      where: { id: session.id },
      data: {
        status: "COMPLETED",
        providerRequestId,
        actualAudioSeconds: actualSeconds,
        chargedMinutes: new Prisma.Decimal(charged),
        completedAt: new Date(),
      },
    });
    await tx.usageLedger.createMany({
      data: [
        {
          userId: user.id,
          sessionId: session.id,
          type: UsageEntryType.CHARGE,
          minutes: new Prisma.Decimal(charged),
          billingPeriodStart,
        },
        {
          userId: user.id,
          sessionId: session.id,
          type: UsageEntryType.RELEASE,
          minutes: new Prisma.Decimal(reserved),
          billingPeriodStart,
        },
      ],
    });

    const settings = await tx.userSettings.findUnique({
      where: { userId: user.id },
      select: { historyEnabled: true, historyRetentionDays: true },
    });
    let historySaved = false;
    if (settings?.historyEnabled && transcript.trim()) {
      await tx.transcriptionHistory.create({
        data: {
          userId: user.id,
          sessionId: session.id,
          transcript,
          durationSeconds: actualSeconds,
        },
      });
      historySaved = true;
    }
    return { duplicate: false, historySaved };
  });
}

export async function failTranscription(
  authSubject: string,
  sessionId: string,
  failureCode: string,
): Promise<{ duplicate: boolean }> {
  const prisma = getPrismaClient();
  return prisma.$transaction(async (tx) => {
    const session = await tx.transcriptionSession.findFirst({
      where: { id: sessionId, user: { authSubject } },
      select: { id: true, userId: true, status: true, reservedMinutes: true, subscription: { select: { periodStart: true } }, createdAt: true },
    });
    if (!session) {
      throw new ApiError("The transcription session was not found.", 404);
    }
    if (["FAILED", "CANCELED"].includes(session.status)) {
      return { duplicate: true };
    }
    if (session.status === "COMPLETED") {
      throw new ApiError("A completed transcription cannot be refunded.", 409);
    }

    await tx.transcriptionSession.update({
      where: { id: session.id },
      data: { status: "FAILED", failureCode: failureCode.slice(0, 100), completedAt: new Date() },
    });
    await tx.usageLedger.create({
      data: {
        userId: session.userId,
        sessionId: session.id,
        type: UsageEntryType.RELEASE,
        minutes: session.reservedMinutes,
        billingPeriodStart: periodStartAtUtcMonth(session.subscription?.periodStart ?? session.createdAt),
      },
    });
    return { duplicate: false };
  });
}
