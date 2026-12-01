import { describe, expect, it } from "vitest";
import { formatPrice, ProductInput, stockLabel } from "./index.js";

describe("ProductInput", () => {
  it("accepts a valid product and defaults stock", () => {
    const parsed = ProductInput.parse({ name: "Widget", sku: "WID-0001", price: 3 });
    expect(parsed.stock).toBe(0);
  });

  it("rejects a bad sku", () => {
    expect(ProductInput.safeParse({ name: "Widget", sku: "nope", price: 3 }).success).toBe(false);
  });
});

describe("format helpers", () => {
  it("formats prices", () => expect(formatPrice(12.5)).toBe("$12.50"));
  it.each([
    [0, "Out of stock"],
    [3, "Only 3 left"],
    [10, "10 in stock"],
  ])("stockLabel(%i) = %s", (n, label) => expect(stockLabel(n)).toBe(label));
});
