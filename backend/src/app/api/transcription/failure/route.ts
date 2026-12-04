import { NextResponse } from "next/server";
import { z } from "zod";
import { requireUser } from "@/lib/auth";
import { errorResponse, RequestValidationError } from "@/lib/http";
import { readJsonBody } from "@/lib/request";
import { failTranscription } from "@/lib/transcription";

export const runtime = "nodejs";

const requestSchema = z.object({
  sessionId: z.string().uuid(),
  failureCode: z.string().min(1).max(100),
});

export async function POST(request: Request): Promise<NextResponse> {
  try {
    const user = await requireUser(request);
    const input = requestSchema.safeParse(await readJsonBody(request));
    if (!input.success) {
      throw new RequestValidationError("The failure payload is invalid.");
    }
    const result = await failTranscription(
      user.authSubject,
      input.data.sessionId,
      input.data.failureCode,
    );
    return NextResponse.json({ status: "failed", ...result });
  } catch (error) {
    return errorResponse(error);
  }
}
