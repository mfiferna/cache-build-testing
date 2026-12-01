import type { Product, ProductInput } from "@repo/shared";

export class ProductStore {
  #nextId = 1;
  #items = new Map<number, Product>();

  list(): Product[] {
    return [...this.#items.values()];
  }

  get(id: number): Product | undefined {
    return this.#items.get(id);
  }

  add(input: ProductInput): Product {
    if (this.list().some((p) => p.sku === input.sku)) {
      throw new Error(`SKU ${input.sku} already exists`);
    }
    const product: Product = { ...input, id: this.#nextId++, createdAt: new Date().toISOString() };
    this.#items.set(product.id, product);
    return product;
  }
}
