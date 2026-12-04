import { Buffer } from "node:buffer";
import { NextResponse } from "next/server";
import { PlanCode } from "@prisma/client";
import { z } from "zod";
import { requireUser } from "@/lib/auth";
import { errorResponse, ApiError, RequestValidationError } from "@/lib/http";
import { getPrismaClient } from "@/lib/prisma";
import { readJsonBody } from "@/lib/request";

export const runtime = "nodejs";

const requestSchema = z.object({
  plan: z.enum(["PLUS", "PRO", "POWER"]),
});

function razorpayPlanId(plan: PlanCode): string | undefined {
  switch (plan) {
    case "PLUS":
      return process.env.RAZORPAY_PLUS_PLAN_ID;
    case "PRO":
      return process.env.RAZORPAY_PRO_PLAN_ID;
    case "POWER":
      return process.env.RAZORPAY_POWER_PLAN_ID;
    case "FREE":
      return undefined;
  }
}

export async function POST(request: Request): Promise<NextResponse> {
  try {
    const user = await requireUser(request);
    const input = requestSchema.safeParse(await readJsonBody(request));
    if (!input.success) {
      throw new RequestValidationError("Choose a valid paid plan.");
    }

    const keyId = process.env.RAZORPAY_KEY_ID;
    const keySecret = process.env.RAZORPAY_KEY_SECRET;
    const planId = razorpayPlanId(input.data.plan);
    if (!keyId || !keySecret || !planId) {
      throw new ApiError("Paid subscription checkout is not configured.", 503);
    }

    const prisma = getPrismaClient();
    const plan = await prisma.plan.findUnique({ where: { code: input.data.plan } });
    if (!plan?.active) {
      throw new ApiError("This subscription plan is unavailable.", 404);
    }
    const currentSubscription = await prisma.subscription.findFirst({
      where: {
        userId: user.id,
        status: { in: ["ACTIVE", "TRIALING"] },
        periodEnd: { gt: new Date() },
      },
      include: { plan: true },
      orderBy: { periodEnd: "desc" },
    });
    if (currentSubscription?.plan.code === plan.code) {
      throw new ApiError("This plan is already active.", 409);
    }

    const response = await fetch("https://api.razorpay.com/v1/subscriptions", {
      method: "POST",
      headers: {
        Authorization: `Basic ${Buffer.from(`${keyId}:${keySecret}`).toString("base64")}`,
        "Content-Type": "application/json",
      },
      body: JSON.stringify({
        plan_id: planId,
        total_count: 120,
        quantity: 1,
        customer_notify: 1,
        notes: { svaramUserId: user.id, svaramPlan: plan.code },
      }),
      cache: "no-store",
      signal: AbortSignal.timeout(10_000),
    });
    if (!response.ok) {
      console.error("Razorpay subscription creation failed", response.status);
      throw new ApiError("Could not start subscription checkout.", 502);
    }

    const subscription: unknown = await response.json();
    if (
      typeof subscription !== "object" ||
      subscription === null ||
      !("id" in subscription) ||
      typeof subscription.id !== "string" ||
      !("short_url" in subscription) ||
      typeof subscription.short_url !== "string"
    ) {
      throw new ApiError("The billing provider returned an invalid response.", 502);
    }

    const start = new Date();
    const end = new Date(Date.UTC(start.getUTCFullYear(), start.getUTCMonth() + 1, start.getUTCDate()));
    await prisma.subscription.create({
      data: {
        userId: user.id,
        planId: plan.id,
        status: "PENDING",
        periodStart: start,
        periodEnd: end,
        billingProvider: "razorpay",
        providerSubscriptionId: subscription.id,
      },
    });

    return NextResponse.json({
      subscriptionId: subscription.id,
      checkoutUrl: subscription.short_url,
      status: "PENDING",
    });
  } catch (error) {
    return errorResponse(error);
  }
}
