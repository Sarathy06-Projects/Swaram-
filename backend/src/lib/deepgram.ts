import { ApiError } from "@/lib/http";

const grantEndpoint = "https://api.deepgram.com/v1/auth/grant";

export type TemporaryDeepgramToken = {
  accessToken: string;
  expiresIn: number;
};

export async function createTemporaryDeepgramToken(
  fetchImplementation: typeof fetch = fetch,
): Promise<TemporaryDeepgramToken> {
  const apiKey = process.env.DEEPGRAM_API_KEY;
  if (!apiKey) {
    throw new ApiError("Transcription is not configured on the server.", 503);
  }

  const response = await fetchImplementation(grantEndpoint, {
    method: "POST",
    headers: {
      Authorization: `Token ${apiKey}`,
      "Content-Type": "application/json",
    },
    body: JSON.stringify({ ttl_seconds: 30 }),
    cache: "no-store",
    signal: AbortSignal.timeout(8_000),
  });

  if (!response.ok) {
    console.error("Deepgram temporary-token request failed", response.status);
    throw new ApiError("Could not authorize transcription with the provider.", 502);
  }

  const body: unknown = await response.json();
  if (
    typeof body !== "object" ||
    body === null ||
    !("access_token" in body) ||
    typeof body.access_token !== "string" ||
    !("expires_in" in body) ||
    typeof body.expires_in !== "number"
  ) {
    throw new ApiError("The provider returned an invalid authorization response.", 502);
  }

  return { accessToken: body.access_token, expiresIn: body.expires_in };
}
