import { useEffect, useState } from 'react'
import { api, fmtDate, rupees } from './api'

const NEXT_STATUS = { Pending: 'Paid', Paid: 'Shipped' }

export default function Admin() {
  const [products, setProducts] = useState([])
  const [categories, setCategories] = useState([])
  const [orders, setOrders] = useState([])
  const [form, setForm] = useState({ name: '', price: '', stock: '', categoryId: '' })
  const [error, setError] = useState('')

  async function load() {
    const [p, c, o] = await Promise.all([
      api('/products?pageSize=50'), api('/categories'), api('/orders/all'),
    ])
    if (p.ok) setProducts(p.data.items)
    if (c.ok) setCategories(c.data)
    if (o.ok) setOrders(o.data)
  }
  useEffect(() => { load() }, [])

  const set = (field) => (e) => setForm({ ...form, [field]: e.target.value })

  async function addProduct(e) {
    e.preventDefault()
    setError('')
    const { ok, data } = await api('/products', {
      method: 'POST',
      body: {
        name: form.name,
        pricePaise: Math.round(parseFloat(form.price) * 100),
        stock: Number(form.stock),
        categoryId: Number(form.categoryId),
      },
    })
    if (!ok) return setError(data?.title ?? 'Could not add the product.')
    setForm({ name: '', price: '', stock: '', categoryId: '' })
    load()
  }

  async function restock(p) {
    await api(`/products/${p.id}`, { method: 'PUT', body: { ...p, stock: p.stock + 10 } })
    load()
  }

  async function remove(p) {
    await api(`/products/${p.id}`, { method: 'DELETE' })
    load()
  }

  async function advance(order) {
    await api(`/orders/${order.id}/status`, { method: 'PUT', body: { status: NEXT_STATUS[order.status] } })
    load()
  }

  return (
    <section>
      <h2>Add a product</h2>
      <form onSubmit={addProduct} className="filters">
        <input placeholder="Name" value={form.name} onChange={set('name')} required />
        <input placeholder="Price (₹)" type="number" step="0.01" value={form.price} onChange={set('price')} required />
        <input placeholder="Stock" type="number" value={form.stock} onChange={set('stock')} required />
        <select value={form.categoryId} onChange={set('categoryId')} required>
          <option value="">Category</option>
          {categories.map(c => <option key={c.id} value={c.id}>{c.name}</option>)}
        </select>
        <button>Add</button>
      </form>
      {error && <p className="error">{error}</p>}

      <h2>Products</h2>
      <table>
        <thead><tr><th>Name</th><th>Category</th><th>Price</th><th>Stock</th><th></th></tr></thead>
        <tbody>
          {products.map(p => (
            <tr key={p.id}>
              <td>{p.name}</td>
              <td>{p.categoryName}</td>
              <td>{rupees(p.pricePaise)}</td>
              <td>{p.stock}</td>
              <td>
                <button onClick={() => restock(p)}>+10 stock</button>{' '}
                <button onClick={() => remove(p)}>Delete</button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>

      <h2>All orders</h2>
      <table>
        <thead><tr><th>#</th><th>Date</th><th>Total</th><th>Status</th><th></th></tr></thead>
        <tbody>
          {orders.map(o => (
            <tr key={o.id}>
              <td>{o.id}</td>
              <td>{fmtDate(o.createdAtUtc)}</td>
              <td>{rupees(o.totalPaise)}</td>
              <td>{o.status}</td>
              <td>{NEXT_STATUS[o.status] && (
                <button onClick={() => advance(o)}>Mark {NEXT_STATUS[o.status]}</button>
              )}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </section>
  )
}