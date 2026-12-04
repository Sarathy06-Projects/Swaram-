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
        status: { in: ["ACTIVE", "TRIALING"] },
        periodEnd: { gt: new Date() },
      },
      include: { plan: { select: { code: true, name: true } } },
      orderBy: { periodEnd: "desc" },
    });
    return NextResponse.json({
      id: user.id,
      email: user.email,
      plan: subscription?.plan ?? { code: "FREE", name: "Free" },
    });
  } catch (error) {
    return errorResponse(error);
  }
}
