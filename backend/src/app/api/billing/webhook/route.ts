import { createHmac, timingSafeEqual } from "node:crypto";
import { NextResponse } from "next/server";
import { Prisma } from "@prisma/client";
import { getPrismaClient } from "@/lib/prisma";

export const runtime = "nodejs";

type RazorpaySubscriptionEntity = {
  id?: string;
  status?: string;
  current_start?: number;
  current_end?: number;
  notes?: { svaramUserId?: string; svaramPlan?: string };
};

function verifySignature(body: Buffer, signature: string, secret: string): boolean {
  const expected = createHmac("sha256", secret).update(body).digest();
  let actual: Buffer;
  try {
    actual = Buffer.from(signature, "hex");
  } catch {
    return false;
  }
  return actual.length === expected.length && timingSafeEqual(actual, expected);
}

function epochDate(value: number | undefined, fallback: Date): Date {
  return typeof value === "number" && Number.isFinite(value)
    ? new Date(value * 1000)
    : fallback;
}

export async function POST(request: Request): Promise<NextResponse> {
  const secret = process.env.RAZORPAY_WEBHOOK_SECRET;
  const signature = request.headers.get("x-razorpay-signature");
  const eventId = request.headers.get("x-razorpay-event-id");
  if (!secret || !signature || !eventId) {
    return NextResponse.json({ error: "Webhook is not configured." }, { status: 503 });
  }

  const body = Buffer.from(await request.arrayBuffer());
  if (body.byteLength > 256 * 1024) {
    return NextResponse.json({ error: "Webhook body is too large." }, { status: 413 });
  }
  if (!verifySignature(body, signature, secret)) {
    return NextResponse.json({ error: "Invalid webhook signature." }, { status: 401 });
  }

  try {
    const payload: unknown = JSON.parse(body.toString("utf8"));
    if (typeof payload !== "object" || payload === null || !("event" in payload)) {
      return NextResponse.json({ error: "Invalid webhook payload." }, { status: 400 });
    }
    const eventType = String(payload.event);
    const subscriptionData =
      "payload" in payload && typeof payload.payload === "object" && payload.payload !== null
        ? payload.payload
        : null;
    const subscriptionObject =
      subscriptionData && "subscription" in subscriptionData &&
      typeof subscriptionData.subscription === "object" && subscriptionData.subscription !== null
        ? subscriptionData.subscription
        : null;
    const entity =
      subscriptionObject && "entity" in subscriptionObject &&
      typeof subscriptionObject.entity === "object" && subscriptionObject.entity !== null
        ? (subscriptionObject.entity as RazorpaySubscriptionEntity)
        : null;

    const prisma = getPrismaClient();
    await prisma.$transaction(async (tx) => {
      await tx.billingEvent.create({
        data: {
          provider: "razorpay",
          providerEventId: eventId,
          eventType,
        },
      });

      if (!entity?.id) {
        return;
      }

      if (eventType === "subscription.activated" || eventType === "subscription.charged") {
        const periodStart = epochDate(entity.current_start, new Date());
        const periodEnd = epochDate(
          entity.current_end,
          new Date(Date.UTC(periodStart.getUTCFullYear(), periodStart.getUTCMonth() + 1, periodStart.getUTCDate())),
        );
        await tx.subscription.updateMany({
          where: { providerSubscriptionId: entity.id, status: { in: ["PENDING", "ACTIVE", "TRIALING"] } },
          data: { status: "ACTIVE", periodStart, periodEnd, renewalAt: periodEnd },
        });
      } else if (eventType === "subscription.cancelled") {
        await tx.subscription.updateMany({
          where: { providerSubscriptionId: entity.id },
          data: { status: "CANCELED" },
        });
      } else if (eventType === "subscription.halted") {
        await tx.subscription.updateMany({
          where: { providerSubscriptionId: entity.id, status: "ACTIVE" },
          data: { status: "PAST_DUE" },
        });
      }
    });
    return NextResponse.json({ received: true });
  } catch (error) {
    if (
      error instanceof Prisma.PrismaClientKnownRequestError &&
      error.code === "P2002"
    ) {
      return NextResponse.json({ received: true, duplicate: true });
    }
    console.error("Razorpay webhook processing failed", error instanceof Error ? error.name : "UnknownError");
    return NextResponse.json({ error: "Webhook processing failed." }, { status: 500 });
  }
}
