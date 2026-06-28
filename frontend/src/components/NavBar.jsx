import './NavBar.css'

const TABS = [
  { key: 'sync', label: 'Documents Sync' },
  { key: 'orders', label: 'Orders' },
  { key: 'logs', label: 'Sync Logs' },
  { key: 'google', label: 'Google Sheets' },
]

export default function NavBar({ activeTab, onTabChange }) {
  return (
    <nav className="navbar">
      <div className="navbar-brand">
        <span className="navbar-logo-box">SGS</span>
        <span className="navbar-title">ORDER MANAGEMENT</span>
      </div>
      <div className="navbar-tabs">
        {TABS.map((tab) => (
          <button
            key={tab.key}
            className={`tab-btn${activeTab === tab.key ? ' active' : ''}`}
            onClick={() => onTabChange(tab.key)}
          >
            {tab.label}
          </button>
        ))}
      </div>
    </nav>
  )
}
