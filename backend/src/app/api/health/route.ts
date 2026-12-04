import { getPrismaClient } from "@/lib/prisma";
import { NextResponse } from "next/server";

export const runtime = "nodejs";

export async function GET(): Promise<NextResponse> {
  if (!process.env.DATABASE_URL) {
    return NextResponse.json(
      { status: "unavailable", database: "not_configured" },
      { status: 503 },
    );
  }

  try {
    await getPrismaClient().$queryRaw`SELECT 1`;
    return NextResponse.json({ status: "ok", database: "ok" });
  } catch (error) {
    console.error(
      "Database health check failed",
      error instanceof Error ? error.name : "UnknownError",
    );
    return NextResponse.json(
      { status: "unavailable", database: "unavailable" },
      { status: 503 },
    );
  }
}
