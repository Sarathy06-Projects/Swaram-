import { createNeonAuth } from "@neon/auth/next/server";
import { NextResponse } from "next/server";

export const runtime = "nodejs";

const authHandlers =
  process.env.NEON_AUTH_BASE_URL && process.env.NEON_AUTH_COOKIE_SECRET
    ? createNeonAuth({
        baseUrl: process.env.NEON_AUTH_BASE_URL,
        cookies: { secret: process.env.NEON_AUTH_COOKIE_SECRET },
      }).handler()
    : null;

function unavailable(): NextResponse {
  return NextResponse.json({ error: "Authentication is not configured." }, { status: 503 });
}

export const GET = authHandlers?.GET ?? unavailable;
export const POST = authHandlers?.POST ?? unavailable;
export const PUT = authHandlers?.PUT ?? unavailable;
export const PATCH = authHandlers?.PATCH ?? unavailable;
export const DELETE = authHandlers?.DELETE ?? unavailable;
