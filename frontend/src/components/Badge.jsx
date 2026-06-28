import './Badge.css'

const STATUS_CLASS = {
  Created: 'badge-created',
  Sent: 'badge-sent',
  Signed: 'badge-signed',
  Rejected: 'badge-rejected',
  Cancelled: 'badge-cancelled',
  Success: 'sync-success',
  PartialSuccess: 'sync-partial',
  Failed: 'sync-failed',
}

const ACTION_CLASS = {
  Created: 'action-created',
  Updated: 'action-updated',
  Skipped: 'action-skipped',
}

export function StatusBadge({ status }) {
  const cls = STATUS_CLASS[status] ?? 'badge-sent'
  return <span className={`badge ${cls}`}>{status}</span>
}

export function ActionBadge({ action }) {
  const cls = ACTION_CLASS[action] ?? 'action-skipped'
  return <span className={`badge ${cls}`}>{action}</span>
}

export function SyncStatusBadge({ status }) {
  const cls = STATUS_CLASS[status] ?? 'sync-failed'
  return <span className={`badge sync-badge ${cls}`}>{status}</span>
}
