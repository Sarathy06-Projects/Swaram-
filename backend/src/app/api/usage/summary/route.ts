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
    const subscription = await prisma.subscription.findFirst({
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
      return NextResponse.json({ error: "No active subscription was found." }, { status: 409 });
    }
    const billingPeriodStart = new Date(
      Date.UTC(subscription.periodStart.getUTCFullYear(), subscription.periodStart.getUTCMonth(), 1),
    );
    const ledger = await prisma.usageLedger.groupBy({
      by: ["type"],
      where: { userId: user.id, billingPeriodStart },
      _sum: { minutes: true },
    });
    const total = (type: string) =>
      Number(ledger.find((entry) => entry.type === type)?._sum.minutes ?? 0);
    const charged = Math.max(0, total("CHARGE") - total("REFUND"));
    const reserved = Math.max(0, total("RESERVATION") - total("RELEASE"));
    return NextResponse.json({
      allowanceMinutes: subscription.plan.includedMinutes,
      chargedMinutes: charged,
      reservedMinutes: reserved,
      remainingMinutes: Math.max(0, subscription.plan.includedMinutes - charged - reserved),
      periodStart: subscription.periodStart,
      periodEnd: subscription.periodEnd,
    });
  } catch (error) {
    return errorResponse(error);
  }
}
