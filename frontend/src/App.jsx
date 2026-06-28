import { useState } from 'react'
import NavBar from './components/NavBar.jsx'
import DocumentsSync from './components/DocumentsSync.jsx'
import Orders from './components/Orders.jsx'
import SyncLogs from './components/SyncLogs.jsx'

export default function App() {
  const [activeTab, setActiveTab] = useState('sync')

  return (
    <>
      <NavBar activeTab={activeTab} onTabChange={setActiveTab} />
      {activeTab === 'sync'   && <DocumentsSync />}
      {activeTab === 'orders' && <Orders />}
      {activeTab === 'logs'   && <SyncLogs />}
      {activeTab === 'google' && <SyncLogs showGoogleHeader />}
    </>
  )
}
