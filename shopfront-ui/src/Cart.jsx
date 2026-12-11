import { useEffect, useState } from 'react'
import { api, rupees } from './api'

export default function Cart({ onOrdered }) {
  const [cart, setCart] = useState({ lines: [], totalPaise: 0 })
  const [error, setError] = useState('')

  const load = () => api('/cart').then(r => r.ok && setCart(r.data))
  useEffect(() => { load() }, [])

  async function setQuantity(productId, quantity) {
    await api(`/cart/items/${productId}`, { method: 'PUT', body: { quantity } })
    load()
  }

  async function remove(productId) {
    await api(`/cart/items/${productId}`, { method: 'DELETE' })
    load()
  }

  async function checkout() {
    setError('')
    const { ok, data } = await api('/orders', { method: 'POST' })
    if (!ok) return setError(data?.detail ?? data?.title ?? 'Checkout failed.')
    onOrdered()
  }

  if (cart.lines.length === 0) return <p>Your cart is empty.</p>

  return (
    <section>
      <h2>Your cart</h2>
      <table>
        <thead><tr><th>Product</th><th>Price</th><th>Quantity</th><th>Total</th><th></th></tr></thead>
        <tbody>
          {cart.lines.map(l => (
            <tr key={l.productId}>
              <td>{l.productName}</td>
              <td>{rupees(l.unitPricePaise)}</td>
              <td>
                <select value={l.quantity} onChange={e => setQuantity(l.productId, Number(e.target.value))}>
                  {Array.from({ length: 10 }, (_, i) => i + 1).map(n => <option key={n}>{n}</option>)}
                </select>
              </td>
              <td>{rupees(l.lineTotalPaise)}</td>
              <td><button onClick={() => remove(l.productId)}>Remove</button></td>
            </tr>
          ))}
        </tbody>
      </table>
      <p><strong>Total: {rupees(cart.totalPaise)}</strong></p>
      {error && <p className="error">{error}</p>}
      <button onClick={checkout}>Place order</button>
    </section>
  )
}