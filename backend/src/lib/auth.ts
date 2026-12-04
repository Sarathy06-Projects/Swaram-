import { createRemoteJWKSet, jwtVerify, type JWTPayload } from "jose";
import { getPrismaClient } from "@/lib/prisma";

type AuthenticatedUser = {
  id: string;
  authSubject: string;
  email: string;
};

let remoteJwks: ReturnType<typeof createRemoteJWKSet> | undefined;

function getAuthConfiguration(): { baseUrl: URL; issuer: string } {
  const configuredUrl = process.env.NEON_AUTH_BASE_URL;
  if (!configuredUrl) {
    throw new Error("Authentication is not configured");
  }

  const baseUrl = new URL(configuredUrl);
  if (baseUrl.protocol !== "https:" && process.env.NODE_ENV === "production") {
    throw new Error("Authentication URL must use HTTPS");
  }

  return { baseUrl, issuer: baseUrl.origin };
}

export async function verifyAccessToken(token: string): Promise<JWTPayload> {
  const { baseUrl, issuer } = getAuthConfiguration();
  const jwksUrl = process.env.NEON_AUTH_JWKS_URL
    ? new URL(process.env.NEON_AUTH_JWKS_URL)
    : new URL(".well-known/jwks.json", `${baseUrl.toString().replace(/\/?$/, "/")}`);
  remoteJwks ??= createRemoteJWKSet(jwksUrl);

  const { payload } = await jwtVerify(token, remoteJwks, {
    algorithms: ["EdDSA"],
    issuer,
    audience: issuer,
  });
  if (typeof payload.sub !== "string" || typeof payload.email !== "string") {
    throw new Error("Access token is missing required identity claims");
  }
  if (payload.emailVerified !== true || payload.banned === true) {
    throw new Error("Account is not eligible to use Svaram");
  }
  return payload;
}

export async function requireUser(request: Request): Promise<AuthenticatedUser> {
  const authorization = request.headers.get("authorization");
  if (!authorization?.startsWith("Bearer ")) {
    throw new AuthenticationError("A bearer access token is required");
  }

  let payload: JWTPayload;
  try {
    payload = await verifyAccessToken(authorization.slice(7));
  } catch {
    throw new AuthenticationError("The access token is invalid or expired");
  }

  const prisma = getPrismaClient();
  const user = await prisma.user.upsert({
    where: { authSubject: payload.sub! },
    update: { email: payload.email as string },
    create: {
      authSubject: payload.sub!,
      email: payload.email as string,
    },
    select: { id: true, authSubject: true, email: true, status: true },
  });

  if (user.status !== "ACTIVE") {
    throw new AuthenticationError("This account is not active");
  }

  await prisma.userSettings.upsert({
    where: { userId: user.id },
    update: {},
    create: { userId: user.id },
  });

  return { id: user.id, authSubject: user.authSubject, email: user.email };
}

export class AuthenticationError extends Error {
  constructor(message: string) {
    super(message);
    this.name = "AuthenticationError";
  }
}
