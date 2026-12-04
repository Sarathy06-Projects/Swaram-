import { afterEach, describe, expect, it, vi } from "vitest";
import { createTemporaryDeepgramToken } from "@/lib/deepgram";

describe("temporary Deepgram authorization", () => {
  afterEach(() => {
    vi.unstubAllEnvs();
  });

  it("requests a 30-second usage token using the server-only key", async () => {
    vi.stubEnv("DEEPGRAM_API_KEY", "test-server-key");
    const fetchMock = vi.fn<typeof fetch>().mockResolvedValue(
      Response.json({ access_token: "temporary-jwt", expires_in: 30 }),
    );

    await expect(createTemporaryDeepgramToken(fetchMock)).resolves.toEqual({
      accessToken: "temporary-jwt",
      expiresIn: 30,
    });

    expect(fetchMock).toHaveBeenCalledOnce();
    const [url, options] = fetchMock.mock.calls[0]!;
    expect(url).toBe("https://api.deepgram.com/v1/auth/grant");
    expect(new Headers(options?.headers).get("authorization")).toBe("Token test-server-key");
    expect(JSON.parse(String(options?.body))).toEqual({ ttl_seconds: 30 });
  });

  it("fails closed when the provider key is missing", async () => {
    vi.stubEnv("DEEPGRAM_API_KEY", "");
    const fetchMock = vi.fn<typeof fetch>();

    await expect(createTemporaryDeepgramToken(fetchMock)).rejects.toThrow("not configured");
    expect(fetchMock).not.toHaveBeenCalled();
  });
});
