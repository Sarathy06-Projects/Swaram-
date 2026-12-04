import { describe, expect, it } from "vitest";
import { assertReservationAvailable, getAvailableMinutes } from "@/lib/usage";

describe("usage reservations", () => {
  it("subtracts charged and outstanding reservations from the monthly allowance", () => {
    expect(getAvailableMinutes({
      allowanceMinutes: 30,
      chargedMinutes: 8,
      reservedMinutes: 5,
    })).toBe(17);
  });

  it("never reports negative remaining minutes", () => {
    expect(getAvailableMinutes({
      allowanceMinutes: 30,
      chargedMinutes: 31,
      reservedMinutes: 1,
    })).toBe(0);
  });

  it("rejects reservations that exceed available quota", () => {
    expect(() => assertReservationAvailable({
      allowanceMinutes: 30,
      chargedMinutes: 25,
      reservedMinutes: 0,
    }, 10)).toThrow("not enough transcription minutes");
  });
});
