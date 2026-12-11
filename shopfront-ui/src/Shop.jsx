import { useEffect, useState } from 'react'
import { api, rupees } from './api'

export default function Shop({ onNotice }) {
  const [categories, setCategories] = useState([])
  const [filters, setFilters] = useState({ search: '', categoryId: '', sort: '', page: 1 })
  const [result, setResult] = useState({ items: [], totalCount: 0, page: 1, pageSize: 8 })

  useEffect(() => {
    api('/categories').then(r => r.ok && setCategories(r.data))
  }, [])

  useEffect(() => {
    let cancelled = false
    const params = new URLSearchParams({ page: filters.page, pageSize: 8 })
    if (filters.search) params.set('search', filters.search)
    if (filters.categoryId) params.set('categoryId', filters.categoryId)
    if (filters.sort) params.set('sort', filters.sort)

    api(`/products?${params}`).then(r => {
      if (!cancelled && r.ok) setResult(r.data)
    })
    return () => { cancelled = true }
  }, [filters])

  const update = (changes) => setFilters({ ...filters, page: 1, ...changes })
  const pages = Math.max(1, Math.ceil(result.totalCount / result.pageSize))

  async function addToCart(product) {
    const cart = await api('/cart')
    const current = cart.data?.lines.find(l => l.productId === product.id)?.quantity ?? 0
    const { ok } = await api(`/cart/items/${product.id}`, {
      method: 'PUT',
      body: { quantity: Math.min(current + 1, 10) },
    })
    onNotice(ok ? `${product.name} added to your cart.` : 'Could not add to cart.')
  }

  return (
    <section>
      <div className="filters">
        <input placeholder="Search products" value={filters.search}
               onChange={e => update({ search: e.target.value })} />
        <select value={filters.categoryId} onChange={e => update({ categoryId: e.target.value })}>
          <option value="">All categories</option>
          {categories.map(c => <option key={c.id} value={c.id}>{c.name}</option>)}
        </select>
        <select value={filters.sort} onChange={e => update({ sort: e.target.value })}>
          <option value="">Sort by name</option>
          <option value="price_asc">Price: low to high</option>
          <option value="price_desc">Price: high to low</option>
        </select>
      </div>

      <div className="grid">
        {result.items.map(p => (
          <article key={p.id} className="card">
            <h3>{p.name}</h3>
            <p>{p.description}</p>
            <p><strong>{rupees(p.pricePaise)}</strong> · {p.stock > 0 ? `${p.stock} in stock` : 'Out of stock'}</p>
            <button disabled={p.stock === 0} onClick={() => addToCart(p)}>Add to cart</button>
          </article>
        ))}
      </div>

      <p>
        <button disabled={filters.page <= 1}
                onClick={() => setFilters({ ...filters, page: filters.page - 1 })}>Previous</button>
        {' '}Page {filters.page} of {pages}{' '}
        <button disabled={filters.page >= pages}
                onClick={() => setFilters({ ...filters, page: filters.page + 1 })}>Next</button>
      </p>
    </section>
  )
}