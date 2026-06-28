import { useState, useEffect } from 'react'
import { getSyncLogs, sendLatestToGoogle } from '../api/client.js'
import { SyncStatusBadge } from './Badge.jsx'
import './SyncLogs.css'

function fmtDate(iso) {
  if (!iso) return '—'
  const d = new Date(iso)
  const date = d.toLocaleDateString('en-GB', { year: '2-digit', month: '2-digit', day: '2-digit' })
  const time = d.toLocaleTimeString('en-GB', { hour: '2-digit', minute: '2-digit' })
  return `${date} ${time}`
}

function shortId(id) {
  return id?.slice(0, 8) ?? '—'
}

export default function SyncLogs({ showGoogleHeader = false }) {
  const [logs, setLogs] = useState([])
  const [loading, setLoading] = useState(true)
  const [sending, setSending] = useState(false)
  const [sendStatus, setSendStatus] = useState(null)

  const load = async () => {
    try {
      const data = await getSyncLogs()
      setLogs(data)
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => { load() }, [])

  const handleSendToGoogle = async () => {
    setSending(true)
    setSendStatus(null)
    try {
      const res = await sendLatestToGoogle()
      setSendStatus(res.status ?? 'Sent')
    } catch {
      setSendStatus('Failed')
    } finally {
      setSending(false)
    }
  }

  return (
    <div className="page">
      <div className="card">
        <div className="log-header">
          <h2 className="card-title">
            {showGoogleHeader ? 'Google Sheets — SyncLog' : 'Sync Logs'}
          </h2>
          <div className="log-actions">
            {showGoogleHeader && (
              <>
                <button className="btn-send" onClick={handleSendToGoogle} disabled={sending}>
                  {sending ? 'Sending…' : 'Send latest to Google Sheets'}
                </button>
                {sendStatus && (
                  <span className={`send-status ${sendStatus === 'Sent' ? 'ok' : 'err'}`}>
                    {sendStatus}
                  </span>
                )}
              </>
            )}
            <button className="btn-refresh" onClick={load} disabled={loading}>↻ Refresh</button>
          </div>
        </div>

        <div className="table-wrap">
          <table className="data-table">
            <thead>
              <tr>
                <th>RUNID</th>
                <th>STARTEDAT</th>
                <th>FINISHEDAT</th>
                <th>STATUS</th>
                <th>RECEIVED</th>
                <th>CREATED</th>
                <th>UPDATED</th>
                <th>SKIPPED</th>
                <th>ERROR</th>
              </tr>
            </thead>
            <tbody>
              {loading && (
                <tr><td colSpan={9} className="empty-row">Loading…</td></tr>
              )}
              {!loading && logs.length === 0 && (
                <tr><td colSpan={9} className="empty-row">No sync logs yet. Run a sync first.</td></tr>
              )}
              {logs.map((log) => (
                <tr key={log.id}>
                  <td className="run-id">{shortId(log.id)}</td>
                  <td>{fmtDate(log.startedAt)}</td>
                  <td>{fmtDate(log.finishedAt)}</td>
                  <td><SyncStatusBadge status={log.status} /></td>
                  <td className="num-cell">{log.documentsReceived}</td>
                  <td className="num-cell green">{log.documentsCreated}</td>
                  <td className="num-cell orange">{log.documentsUpdated}</td>
                  <td className="num-cell">{log.documentsSkipped}</td>
                  <td className="err-cell">{log.errorMessage ?? '—'}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  )
}
