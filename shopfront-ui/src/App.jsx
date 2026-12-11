import { useState } from 'react'
import { auth } from './api'
import Login from './Login'
import Shop from './Shop'
import Cart from './Cart'
import Orders from './Orders'
import Admin from './Admin'

export default function App() {
  const [session, setSession] = useState(auth.get())
  const [view, setView] = useState('shop')
  const [notice, setNotice] = useState('')

  if (!session) return <Login onLogin={setSession} />

  const isAdmin = session.roles.includes('Admin')

  function logout() {
    auth.clear()
    setSession(null)
  }

  const tab = (name, label) => (
    <button onClick={() => { setView(name); setNotice('') }} disabled={view === name}>
      {label}
    </button>
  )

  return (
    <main className="app">
      <header>
        <h1>ShopFront</h1>
        <nav>
          {tab('shop', 'Shop')}
          {tab('cart', 'Cart')}
          {tab('orders', 'My orders')}
          {isAdmin && tab('admin', 'Admin')}
          <span>{session.email}</span>
          <button onClick={logout}>Log out</button>
        </nav>
      </header>

      {notice && <p className="notice">{notice}</p>}

      {view === 'shop' && <Shop onNotice={setNotice} />}
      {view === 'cart' && <Cart onOrdered={() => { setView('orders'); setNotice('Order placed. Pay now to confirm it.') }} />}
      {view === 'orders' && <Orders session={session} />}
      {view === 'admin' && isAdmin && <Admin />}
    </main>
  )
}