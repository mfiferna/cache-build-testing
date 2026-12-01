import { useState, type FormEvent } from 'react'
import { ProductInput, type Product } from '@repo/shared'
import { Button, ProductCard } from '@repo/ui'

export function ProductsPanel({ initial = [] }: { initial?: Product[] }) {
  const [products, setProducts] = useState<Product[]>(initial)
  const [error, setError] = useState<string | null>(null)

  function onSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    const form = new FormData(e.currentTarget)
    const parsed = ProductInput.safeParse({
      name: form.get('name'),
      sku: form.get('sku'),
      price: Number(form.get('price')),
      stock: Number(form.get('stock')),
    })
    if (!parsed.success) {
      setError(parsed.error.issues.map((i) => i.message).join('; '))
      return
    }
    setError(null)
    setProducts((prev) => [...prev, { ...parsed.data, id: prev.length + 1, createdAt: new Date().toISOString() }])
  }

  return (
    <section id="products">
      <h2>Products</h2>
      <form onSubmit={onSubmit} aria-label="add product">
        <input name="name" placeholder="Name" aria-label="name" />
        <input name="sku" placeholder="ABC-1234" aria-label="sku" />
        <input name="price" type="number" step="0.01" defaultValue={1} aria-label="price" />
        <input name="stock" type="number" defaultValue={0} aria-label="stock" />
        <Button type="submit">Add</Button>
      </form>
      {error && <p role="alert">{error}</p>}
      {products.map((p) => (
        <ProductCard key={p.id} product={p} />
      ))}
    </section>
  )
}
