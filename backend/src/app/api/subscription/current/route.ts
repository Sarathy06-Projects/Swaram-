import { NextResponse } from "next/server";
import { requireUser } from "@/lib/auth";
import { errorResponse } from "@/lib/http";
import { getPrismaClient } from "@/lib/prisma";

export const runtime = "nodejs";

export async function GET(request: Request): Promise<NextResponse> {
  try {
    const user = await requireUser(request);
    const subscription = await getPrismaClient().subscription.findFirst({
      where: {
        userId: user.id,
        status: { in: ["ACTIVE", "TRIALING", "PENDING"] },
        periodEnd: { gt: new Date() },
      },
      include: { plan: true },
      orderBy: { periodEnd: "desc" },
    });
    return NextResponse.json({
      subscription: subscription
        ? {
            id: subscription.id,
            status: subscription.status,
            periodStart: subscription.periodStart,
            periodEnd: subscription.periodEnd,
            renewalAt: subscription.renewalAt,
            plan: {
              code: subscription.plan.code,
              name: subscription.plan.name,
              monthlyPriceMinor: subscription.plan.monthlyPriceMinor,
              currency: subscription.plan.currency,
              includedMinutes: subscription.plan.includedMinutes,
              maximumRecordingSeconds: subscription.plan.maximumRecordingSeconds,
            },
          }
        : null,
    });
  } catch (error) {
    return errorResponse(error);
  }
}
