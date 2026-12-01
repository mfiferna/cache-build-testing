import Link from "next/link";
import { ProductCard } from "@repo/ui";
import { catalog } from "@/lib/catalog";

export const metadata = { title: "Products" };

export default function ProductsPage() {
  return (
    <main className="mx-auto max-w-3xl p-8">
      <h1 className="mb-4 text-3xl font-semibold">Products</h1>
      <div className="grid grid-cols-1 gap-2 sm:grid-cols-2">
        {catalog.map((p) => (
          <Link key={p.sku} href={`/products/${p.sku}`}>
            <ProductCard product={p} />
          </Link>
        ))}
      </div>
    </main>
  );
}
