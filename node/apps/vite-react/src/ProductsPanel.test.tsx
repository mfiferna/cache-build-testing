import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { afterEach, describe, expect, it } from 'vitest'
import { ProductsPanel } from './ProductsPanel'

afterEach(cleanup)

describe('ProductsPanel', () => {
  it('adds a valid product', () => {
    render(<ProductsPanel />)
    fireEvent.change(screen.getByLabelText('name'), { target: { value: 'Widget' } })
    fireEvent.change(screen.getByLabelText('sku'), { target: { value: 'WID-1234' } })
    fireEvent.submit(screen.getByRole('form', { name: 'add product' }))
    expect(screen.getByText('Widget')).toBeTruthy()
  })

  it('shows validation errors', () => {
    render(<ProductsPanel />)
    fireEvent.submit(screen.getByRole('form', { name: 'add product' }))
    expect(screen.getByRole('alert').textContent).toContain('SKU')
  })
})
