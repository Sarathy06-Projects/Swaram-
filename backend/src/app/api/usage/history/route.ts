import { NextResponse } from "next/server";
import { requireUser } from "@/lib/auth";
import { errorResponse } from "@/lib/http";
import { getPrismaClient } from "@/lib/prisma";

export const runtime = "nodejs";

export async function GET(request: Request): Promise<NextResponse> {
  try {
    const user = await requireUser(request);
    const url = new URL(request.url);
    const limit = Math.min(100, Math.max(1, Number(url.searchParams.get("limit") ?? 50)));
    const entries = await getPrismaClient().usageLedger.findMany({
      where: { userId: user.id },
      orderBy: { createdAt: "desc" },
      take: limit,
      select: {
        type: true,
        minutes: true,
        createdAt: true,
        session: { select: { id: true, status: true, actualAudioSeconds: true } },
      },
    });
    return NextResponse.json({
      entries: entries.map((entry) => ({
        type: entry.type,
        minutes: Number(entry.minutes),
        createdAt: entry.createdAt,
        session: entry.session,
      })),
    });
  } catch (error) {
    return errorResponse(error);
  }
}
