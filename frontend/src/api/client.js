const BASE = '/api'

async function request(path, options = {}) {
  const res = await fetch(`${BASE}${path}`, options)
  if (!res.ok) throw new Error(`HTTP ${res.status}`)
  return res.json()
}

export const syncDocuments = () =>
  request('/sync/documents', { method: 'POST' })

export const getSyncLogs = () =>
  request('/sync/logs')

export const sendLatestToGoogle = () =>
  request('/sync/logs/latest/send-to-google', { method: 'POST' })

export const getAllOrders = () =>
  request('/orders')

export const getOrderDocuments = (orderNumber) =>
  request(`/orders/${encodeURIComponent(orderNumber)}/documents`)
