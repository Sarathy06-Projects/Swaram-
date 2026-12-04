import { ApiError } from "@/lib/http";

export type UsageTotals = {
  allowanceMinutes: number;
  chargedMinutes: number;
  reservedMinutes: number;
};

export function getAvailableMinutes(totals: UsageTotals): number {
  return Math.max(
    0,
    totals.allowanceMinutes - totals.chargedMinutes - totals.reservedMinutes,
  );
}

export function assertReservationAvailable(
  totals: UsageTotals,
  reservationMinutes: number,
): void {
  if (!Number.isFinite(reservationMinutes) || reservationMinutes <= 0) {
    throw new ApiError("The requested recording limit is invalid.", 400);
  }
  if (getAvailableMinutes(totals) < reservationMinutes) {
    throw new ApiError("There are not enough transcription minutes remaining.", 402);
  }
}
