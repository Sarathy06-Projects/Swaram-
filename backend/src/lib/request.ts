import { RequestValidationError } from "@/lib/http";

const MAX_JSON_BYTES = 64 * 1024;

export async function readJsonBody(request: Request): Promise<unknown> {
  const contentLength = Number(request.headers.get("content-length") ?? 0);
  if (contentLength > MAX_JSON_BYTES) {
    throw new RequestValidationError("The request body is too large.");
  }
  const text = await request.text();
  if (new TextEncoder().encode(text).byteLength > MAX_JSON_BYTES) {
    throw new RequestValidationError("The request body is too large.");
  }
  try {
    return JSON.parse(text) as unknown;
  } catch {
    throw new RequestValidationError("The request body must be valid JSON.");
  }
}
