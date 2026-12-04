import { useState, type FormEvent } from 'react'
import { createRoot } from 'react-dom/client'

type Ticket = { id: number; title: string; category: string; priority: string; status: string }

function App() {
  const [key, setKey] = useState('')
  const [title, setTitle] = useState('')
  const [description, setDescription] = useState('')
  const [tickets, setTickets] = useState<Ticket[]>([])
  const [message, setMessage] = useState('')

  async function call(path: string, init: RequestInit = {}) {
    const response = await fetch(path, {
      ...init,
      headers: { 'Content-Type': 'application/json', 'X-Api-Key': key }
    })
    if (!response.ok) throw new Error(`Request failed (${response.status})`)
    return response
  }

  async function load() {
    try {
      setTickets(await (await call('/api/tickets')).json())
      setMessage('')
    } catch (e) { setMessage((e as Error).message) }
  }

  async function create(event: FormEvent) {
    event.preventDefault()
    try {
      await call('/api/tickets', { method: 'POST', body: JSON.stringify({ title, description }) })
      setTitle(''); setDescription('')
      await load()
    } catch (e) { setMessage((e as Error).message) }
  }

  return (
    <main>
      <h1>Smart Helpdesk</h1>
      <input type="password" placeholder="API key" value={key} onChange={e => setKey(e.target.value)} />
      <button onClick={load}>Load tickets</button>
      <form onSubmit={create}>
        <input required maxLength={120} placeholder="Title" value={title} onChange={e => setTitle(e.target.value)} />
        <textarea required maxLength={2000} placeholder="Description" value={description} onChange={e => setDescription(e.target.value)} />
        <button>Create</button>
      </form>
      <p>{message}</p>
      <ul>{tickets.map(t => <li key={t.id}>#{t.id} {t.title} | {t.category} | {t.priority} | {t.status}</li>)}</ul>
    </main>
  )
}

createRoot(document.getElementById('root')!).render(<App />)
