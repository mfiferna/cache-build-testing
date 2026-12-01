import { notFound } from "next/navigation";
import { formatPrice, stockLabel } from "@repo/shared";
import { AddToCart } from "@/components/AddToCart";
import { catalog, findBySku } from "@/lib/catalog";

export function generateStaticParams() {
  return catalog.map((p) => ({ sku: p.sku }));
}

export default async function ProductPage({ params }: { params: Promise<{ sku: string }> }) {
  const { sku } = await params;
  const product = findBySku(sku);
  if (!product) notFound();

  return (
    <main className="mx-auto max-w-xl p-8">
      <h1 className="text-3xl font-semibold">{product.name}</h1>
      <p className="mt-2 font-mono">{product.sku}</p>
      <p className="mt-2 text-xl">{formatPrice(product.price)}</p>
      <p className="mt-1 text-zinc-500">{stockLabel(product.stock)}</p>
      <AddToCart max={product.stock} />
    </main>
  );
}
