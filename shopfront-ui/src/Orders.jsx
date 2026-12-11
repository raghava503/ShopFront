import { useEffect, useState } from 'react'
import { api, fmtDate, rupees } from './api'

export default function Orders({ session }) {
  const [orders, setOrders] = useState([])
  const [message, setMessage] = useState('')

  const load = () => api('/orders').then(r => r.ok && setOrders(r.data))
  useEffect(() => { load() }, [])

  async function pay(order) {
    setMessage('')
    const start = await api(`/payments/orders/${order.id}/start`, { method: 'POST' })
    if (!start.ok) return setMessage(start.data?.title ?? 'Could not start the payment.')

    const { keyId, gatewayOrderId, amountPaise, currency } = start.data

    const checkout = new window.Razorpay({
      key: keyId,
      amount: amountPaise,
      currency,
      name: 'ShopFront',
      description: `Order #${order.id}`,
      order_id: gatewayOrderId,
      prefill: { email: session.email },
      handler: async (response) => {
        const verify = await api(`/payments/orders/${order.id}/verify`, {
          method: 'POST',
          body: {
            razorpayOrderId: response.razorpay_order_id,
            razorpayPaymentId: response.razorpay_payment_id,
            razorpaySignature: response.razorpay_signature,
          },
        })
        setMessage(verify.ok ? 'Payment confirmed. Thank you!' : 'Payment could not be verified.')
        load()
      },
    })
    checkout.on('payment.failed', () => setMessage('Payment failed. You can try again.'))
    checkout.open()
  }

  if (orders.length === 0) return <p>No orders yet.</p>

  return (
    <section>
      <h2>My orders</h2>
      {message && <p className="notice">{message}</p>}
      <table>
        <thead><tr><th>#</th><th>Date</th><th>Items</th><th>Total</th><th>Status</th><th></th></tr></thead>
        <tbody>
          {orders.map(o => (
            <tr key={o.id}>
              <td>{o.id}</td>
              <td>{fmtDate(o.createdAtUtc)}</td>
              <td>{o.items.map(i => `${i.productName} × ${i.quantity}`).join(', ')}</td>
              <td>{rupees(o.totalPaise)}</td>
              <td>{o.status}</td>
              <td>{o.status === 'Pending' && <button onClick={() => pay(o)}>Pay now</button>}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </section>
  )
}