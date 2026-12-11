import { useState } from 'react'
import { api, auth } from './api'

export default function Login({ onLogin }) {
  const [mode, setMode] = useState('login')
  const [form, setForm] = useState({ fullName: '', email: '', password: '' })
  const [error, setError] = useState('')

  const set = (field) => (e) => setForm({ ...form, [field]: e.target.value })

  async function submit(e) {
    e.preventDefault()
    setError('')
    const { ok, data } = await api(`/auth/${mode}`, { method: 'POST', body: form })
    if (!ok) {
      setError(mode === 'login'
        ? 'Wrong email or password.'
        : 'Could not register: the email is taken or the password is too weak (8+ characters with upper, lower, digit and symbol).')
      return
    }
    auth.set(data)
    onLogin(data)
  }

  return (
    <main className="app login">
      <h1>ShopFront</h1>
      <form onSubmit={submit}>
        {mode === 'register' && (
          <input placeholder="Full name" value={form.fullName} onChange={set('fullName')} required />
        )}
        <input type="email" placeholder="Email" value={form.email} onChange={set('email')} required />
        <input type="password" placeholder="Password" value={form.password} onChange={set('password')} required />
        <button>{mode === 'login' ? 'Log in' : 'Create account'}</button>
      </form>
      {error && <p className="error">{error}</p>}
      <p>
        {mode === 'login' ? 'New here? ' : 'Already registered? '}
        <button type="button" onClick={() => setMode(mode === 'login' ? 'register' : 'login')}>
          {mode === 'login' ? 'Register' : 'Log in'}
        </button>
      </p>
    </main>
  )
}