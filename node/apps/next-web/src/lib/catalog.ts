import { ProductInput } from "@repo/shared";

const categories = ["Widget", "Gadget", "Sprocket", "Gizmo", "Doohickey"] as const;

/** A deterministic, build-time product catalog (50 items => 50 prerendered pages). */
export const catalog = Array.from({ length: 50 }, (_, i) => {
  const kind = categories[i % categories.length];
  return {
    id: i + 1,
    ...ProductInput.parse({
      name: `${kind} ${i + 1}`,
      sku: `${kind.slice(0, 3).toUpperCase()}-${String(1000 + i)}`,
      price: Math.round((5 + i * 1.75) * 100) / 100,
      stock: (i * 7) % 13,
    }),
  };
});

export function findBySku(sku: string) {
  return catalog.find((p) => p.sku === sku);
}
