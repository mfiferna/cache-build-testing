import { z } from "zod";

export const ProductInput = z.object({
  name: z.string().min(1).max(200),
  sku: z.string().regex(/^[A-Z]{3}-\d{4}$/, "SKU must look like ABC-1234"),
  price: z.number().positive(),
  stock: z.number().int().nonnegative().default(0),
});

export type ProductInput = z.infer<typeof ProductInput>;

export const Product = ProductInput.extend({
  id: z.number().int().positive(),
  createdAt: z.string(),
});

export type Product = z.infer<typeof Product>;
