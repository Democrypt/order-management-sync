import { useState } from 'react'
import { getOrderDocuments } from '../api/client.js'
import { StatusBadge } from './Badge.jsx'
import './Orders.css'

function fmtDate(iso) {
  if (!iso) return '—'
  return new Date(iso).toLocaleString('en-GB', {
    year: '2-digit', month: '2-digit', day: '2-digit',
    hour: '2-digit', minute: '2-digit',
  })
}

function fmt(amount, currency) {
  return (
    new Intl.NumberFormat('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 }).format(amount) +
    ' ' + currency
  )
}

export default function Orders() {
  const [orderNumber, setOrderNumber] = useState('')
  const [documents, setDocuments] = useState([])
  const [loading, setLoading] = useState(false)
  const [searched, setSearched] = useState(false)
  const [error, setError] = useState(null)

  const handleSearch = async (e) => {
    e.preventDefault()
    if (!orderNumber.trim()) return
    setLoading(true)
    setError(null)
    setSearched(false)
    try {
      const data = await getOrderDocuments(orderNumber.trim())
      setDocuments(data)
      setSearched(true)
    } catch (e) {
      setError('Failed to load documents: ' + e.message)
    } finally {
      setLoading(false)
    }
  }

  return (
    <div className="page">
      <div className="card">
        <h2 className="card-title">Order Documents</h2>

        <form className="search-row" onSubmit={handleSearch}>
          <input
            className="order-input"
            type="text"
            placeholder="Order number, e.g. ORD-001"
            value={orderNumber}
            onChange={(e) => setOrderNumber(e.target.value)}
          />
          <button className="btn-search" type="submit" disabled={loading}>
            {loading ? 'Loading…' : 'Search'}
          </button>
        </form>

        {error && <div className="error-bar">{error}</div>}

        {searched && (
          <>
            <div className="result-label">
              {documents.length === 0
                ? `No documents found for "${orderNumber}"`
                : `${documents.length} document${documents.length !== 1 ? 's' : ''} for ${orderNumber}`}
            </div>

            {documents.length > 0 && (
              <div className="table-wrap">
                <table className="data-table">
                  <thead>
                    <tr>
                      <th>EXTERNAL ID</th>
                      <th>TYPE</th>
                      <th>DOC NUMBER</th>
                      <th>AMOUNT</th>
                      <th>STATUS</th>
                      <th>CREATED</th>
                      <th>UPDATED</th>
                    </tr>
                  </thead>
                  <tbody>
                    {documents.map((doc) => (
                      <tr key={doc.externalId}>
                        <td className="id-cell">{doc.externalId}</td>
                        <td>{doc.documentType}</td>
                        <td>{doc.documentNumber}</td>
                        <td className="amount-cell">{fmt(doc.amount, doc.currency)}</td>
                        <td><StatusBadge status={doc.status} /></td>
                        <td>{fmtDate(doc.createdAt)}</td>
                        <td>{fmtDate(doc.updatedAt)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </>
        )}

        {!searched && !loading && (
          <div className="hint">Enter an order number above and click Search.</div>
        )}
      </div>
    </div>
  )
}
