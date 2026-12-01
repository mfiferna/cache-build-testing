import { formatPrice, stockLabel, type Product } from "@repo/shared";
import { Card } from "./Card.js";

export function ProductCard({ product }: { product: Pick<Product, "name" | "sku" | "price" | "stock"> }) {
  return (
    <Card title={product.name}>
      <p>
        <code>{product.sku}</code> · {formatPrice(product.price)}
      </p>
      <p>{stockLabel(product.stock)}</p>
    </Card>
  );
}
