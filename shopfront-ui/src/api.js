const KEY = 'shopfront-session'

export const auth = {
  get: () => JSON.parse(localStorage.getItem(KEY) ?? 'null'),
  set: (session) => localStorage.setItem(KEY, JSON.stringify(session)),
  clear: () => localStorage.removeItem(KEY),
}

export async function api(path, { method = 'GET', body } = {}) {
  const session = auth.get()
  const res = await fetch(`/api${path}`, {
    method,
    headers: {
      ...(body ? { 'Content-Type': 'application/json' } : {}),
      ...(session ? { Authorization: `Bearer ${session.token}` } : {}),
    },
    body: body ? JSON.stringify(body) : undefined,
  })

  if (res.status === 401 && session) {   // token expired or invalid
    auth.clear()
    window.location.reload()
  }

  const isJson = res.headers.get('content-type')?.includes('json')
  return { ok: res.ok, status: res.status, data: isJson ? await res.json() : null }
}

export const rupees = (paise) =>
  '₹' + (paise / 100).toLocaleString('en-IN', { minimumFractionDigits: 2 })

// The API stores UTC, but a value read back from the database arrives without a "Z",
// so the browser would treat it as local time. Add the Z ourselves.
export const fmtDate = (value) =>
  new Date(value.endsWith('Z') ? value : value + 'Z').toLocaleString('en-IN')