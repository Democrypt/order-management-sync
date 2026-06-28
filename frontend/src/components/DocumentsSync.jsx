import { useState, useEffect, useCallback } from 'react'
import { syncDocuments, getAllOrders, getOrderDocuments } from '../api/client.js'
import { StatusBadge, ActionBadge } from './Badge.jsx'
import './DocumentsSync.css'

function fmt(amount, currency) {
  return (
    new Intl.NumberFormat('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 }).format(amount) +
    ' ' + currency
  )
}

function deriveAction(doc, syncStart) {
  if (!syncStart) return null
  const start = syncStart.getTime()
  if (doc.updatedAt && new Date(doc.updatedAt).getTime() >= start) return 'Updated'
  if (new Date(doc.createdAt).getTime() >= start) return 'Created'
  return 'Skipped'
}

async function fetchAllDocuments(orders) {
  const results = await Promise.all(orders.map((o) => getOrderDocuments(o.orderNumber)))
  return results.flat()
}

export default function DocumentsSync() {
  const [source, setSource] = useState('External Documents API')
  const [period, setPeriod] = useState(() => {
    const d = new Date()
    return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}`
  })
  const [mode, setMode] = useState('Full sync')
  const [documents, setDocuments] = useState([])
  const [syncResult, setSyncResult] = useState(null)
  const [syncStart, setSyncStart] = useState(null)
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState(null)

  const loadDocuments = useCallback(async (start = null) => {
    try {
      const orders = await getAllOrders()
      if (!orders.length) return
      const docs = await fetchAllDocuments(orders)
      docs.sort((a, b) => a.orderNumber.localeCompare(b.orderNumber) || a.documentType.localeCompare(b.documentType))
      setDocuments(docs.map((d) => ({ ...d, _action: deriveAction(d, start) })))
    } catch {
      // silently ignore initial load errors
    }
  }, [])

  useEffect(() => {
    loadDocuments()
  }, [loadDocuments])

  const handleSync = async () => {
    setLoading(true)
    setError(null)
    const start = new Date()
    setSyncStart(start)
    try {
      const result = await syncDocuments()
      setSyncResult(result)
      await loadDocuments(start)
    } catch (e) {
      setError('Sync failed: ' + e.message)
    } finally {
      setLoading(false)
    }
  }

  return (
    <div className="page">
      <div className="card">
        <h2 className="card-title">Пример экрана синхронизации</h2>

        <div className="filter-row">
          <div className="filter-group">
            <label className="filter-label">ИСТОЧНИК</label>
            <select className="filter-select" value={source} onChange={(e) => setSource(e.target.value)}>
              <option>External Documents API</option>
              <option>JSON File</option>
            </select>
          </div>
          <div className="filter-group">
            <label className="filter-label">ПЕРИОД</label>
            <input
              className="filter-input"
              type="text"
              value={period}
              onChange={(e) => setPeriod(e.target.value)}
              placeholder="YYYY-MM"
            />
          </div>
          <div className="filter-group">
            <label className="filter-label">РЕЖИМ</label>
            <select className="filter-select" value={mode} onChange={(e) => setMode(e.target.value)}>
              <option>Full sync</option>
              <option>Incremental</option>
            </select>
          </div>
          <div className="filter-group">
            <label className="filter-label">ДЕЙСТВИЕ</label>
            <button className="btn-run" onClick={handleSync} disabled={loading}>
              {loading ? 'Running…' : 'Run sync'}
            </button>
          </div>
        </div>

        {error && <div className="error-bar">{error}</div>}

        {syncResult && (
          <div className="stats-bar">
            <span className="stat">
              <span className="stat-label">Status</span>
              <span className={`stat-value status-${syncResult.status?.toLowerCase()}`}>{syncResult.status}</span>
            </span>
            <span className="stat-sep" />
            <span className="stat"><span className="stat-label">Received</span><strong>{syncResult.documentsReceived}</strong></span>
            <span className="stat-sep" />
            <span className="stat"><span className="stat-label">Created</span><strong className="green">{syncResult.documentsCreated}</strong></span>
            <span className="stat-sep" />
            <span className="stat"><span className="stat-label">Updated</span><strong className="orange">{syncResult.documentsUpdated}</strong></span>
            <span className="stat-sep" />
            <span className="stat"><span className="stat-label">Skipped</span><strong>{syncResult.documentsSkipped}</strong></span>
            <span className="stat-sep" />
            <span className="stat"><span className="stat-label">Google Sheets</span><strong>{syncResult.googleSheetStatus}</strong></span>
          </div>
        )}

        <div className="table-wrap">
          <table className="data-table">
            <thead>
              <tr>
                <th>EXTERNAL ID</th>
                <th>ORDER</th>
                <th>TYPE</th>
                <th>AMOUNT</th>
                <th>STATUS</th>
                {syncStart && <th>ACTION</th>}
              </tr>
            </thead>
            <tbody>
              {documents.length === 0 && (
                <tr>
                  <td colSpan={syncStart ? 6 : 5} className="empty-row">
                    {loading ? 'Loading…' : 'No documents. Click Run sync to start.'}
                  </td>
                </tr>
              )}
              {documents.map((doc) => (
                <tr key={doc.externalId}>
                  <td className="id-cell">{doc.externalId}</td>
                  <td className="order-cell">{doc.orderNumber}</td>
                  <td>{doc.documentType}</td>
                  <td className="amount-cell">{fmt(doc.amount, doc.currency)}</td>
                  <td><StatusBadge status={doc.status} /></td>
                  {syncStart && <td><ActionBadge action={doc._action ?? 'Skipped'} /></td>}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  )
}
