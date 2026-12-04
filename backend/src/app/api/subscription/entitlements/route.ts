import { NextResponse } from "next/server";
import { requireUser } from "@/lib/auth";
import { errorResponse } from "@/lib/http";
import { getPrismaClient } from "@/lib/prisma";

export const runtime = "nodejs";

export async function GET(request: Request): Promise<NextResponse> {
  try {
    const user = await requireUser(request);
    const prisma = getPrismaClient();
    const now = new Date();
    let subscription = await prisma.subscription.findFirst({
      where: {
        userId: user.id,
        status: { in: ["ACTIVE", "TRIALING"] },
        periodStart: { lte: now },
        periodEnd: { gt: now },
      },
      include: { plan: true },
      orderBy: { periodEnd: "desc" },
    });
    if (!subscription) {
      const freePlan = await prisma.plan.findUnique({ where: { code: "FREE" } });
      if (!freePlan || !freePlan.active) {
        return NextResponse.json({ error: "The free plan is not configured." }, { status: 503 });
      }
      subscription = await prisma.subscription.create({
        data: {
          userId: user.id,
          planId: freePlan.id,
          periodStart: new Date(Date.UTC(now.getUTCFullYear(), now.getUTCMonth(), 1)),
          periodEnd: new Date(Date.UTC(now.getUTCFullYear(), now.getUTCMonth() + 1, 1)),
        },
        include: { plan: true },
      });
    }
    return NextResponse.json({
      plan: subscription.plan.code,
      includedMinutes: subscription.plan.includedMinutes,
      maximumRecordingSeconds: subscription.plan.maximumRecordingSeconds,
      periodStart: subscription.periodStart,
      periodEnd: subscription.periodEnd,
      subscriptionStatus: subscription.status,
    });
  } catch (error) {
    return errorResponse(error);
  }
}
