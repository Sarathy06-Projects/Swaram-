import { NextResponse } from "next/server";
import { z } from "zod";
import { requireUser } from "@/lib/auth";
import { createTemporaryDeepgramToken } from "@/lib/deepgram";
import { errorResponse, RequestValidationError } from "@/lib/http";
import { readJsonBody } from "@/lib/request";
import { failTranscription, reserveTranscription } from "@/lib/transcription";

export const runtime = "nodejs";

const requestSchema = z.object({
  requestedSeconds: z.number().int().positive().max(900),
});

export async function POST(request: Request): Promise<NextResponse> {
  let authSubject: string | undefined;
  let sessionId: string | undefined;
  try {
    const user = await requireUser(request);
    authSubject = user.authSubject;
    const input = requestSchema.safeParse(await readJsonBody(request));
    if (!input.success) {
      throw new RequestValidationError("Provide a valid recording duration.");
    }

    const idempotencyKey = request.headers.get("idempotency-key");
    if (!idempotencyKey || !z.string().uuid().safeParse(idempotencyKey).success) {
      throw new RequestValidationError("A UUID Idempotency-Key header is required.");
    }

    const reservation = await reserveTranscription(
      user.authSubject,
      user.email,
      idempotencyKey,
      input.data.requestedSeconds,
    );
    sessionId = reservation.sessionId;

    const token = await createTemporaryDeepgramToken();
    return NextResponse.json({
      sessionId: reservation.sessionId,
      accessToken: token.accessToken,
      expiresIn: token.expiresIn,
      maximumSeconds: reservation.maximumSeconds,
      provider: "deepgram",
      model: "nova-3",
      language: "multi",
      smartFormat: true,
      punctuate: true,
    });
  } catch (error) {
    if (authSubject && sessionId) {
      try {
        await failTranscription(authSubject, sessionId, "AUTHORIZATION_FAILED");
      } catch (releaseError) {
        console.error(
          "Could not release transcription reservation",
          releaseError instanceof Error ? releaseError.name : "UnknownError",
        );
      }
    }
    return errorResponse(error);
  }
}
