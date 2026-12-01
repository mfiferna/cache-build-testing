const currency = new Intl.NumberFormat("en-US", { style: "currency", currency: "USD" });

export function formatPrice(value: number): string {
  return currency.format(value);
}

export function stockLabel(stock: number): string {
  if (stock <= 0) return "Out of stock";
  if (stock < 5) return `Only ${stock} left`;
  return `${stock} in stock`;
}
