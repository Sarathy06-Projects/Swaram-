import { NextResponse } from "next/server";
import { z } from "zod";
import { requireUser } from "@/lib/auth";
import { errorResponse, RequestValidationError } from "@/lib/http";
import { readJsonBody } from "@/lib/request";
import { reconcileTranscription } from "@/lib/transcription";

export const runtime = "nodejs";

const requestSchema = z.object({
  sessionId: z.string().uuid(),
  providerRequestId: z.string().min(1).max(200),
  actualDurationSeconds: z.number().int().positive().max(3600),
  transcript: z.string().max(100_000),
});

export async function POST(request: Request): Promise<NextResponse> {
  try {
    const user = await requireUser(request);
    const input = requestSchema.safeParse(await readJsonBody(request));
    if (!input.success) {
      throw new RequestValidationError("The completion payload is invalid.");
    }
    const result = await reconcileTranscription(
      user.authSubject,
      input.data.sessionId,
      input.data.providerRequestId,
      input.data.actualDurationSeconds,
      input.data.transcript,
    );
    return NextResponse.json({ status: "completed", ...result });
  } catch (error) {
    return errorResponse(error);
  }
}
