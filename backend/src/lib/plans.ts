import type { PlanCode } from "@prisma/client";

export const planCodes = ["FREE", "PLUS", "PRO", "POWER"] as const satisfies readonly PlanCode[];
