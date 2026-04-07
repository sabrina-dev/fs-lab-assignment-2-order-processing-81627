import { useEffect, useMemo, useState } from 'react'
import './App.css'

type OrderSummary = {
  id: string
  orderNumber: string
  customerId: string
  totalAmount: number
  currency: string
  status: string
  createdAtUtc: string
}

type DashboardSummary = {
  totalOrders: number
  completedOrders: number
  failedOrders: number
  pendingOrders: number
  ordersByStatus: Record<string, number>
}

type OrderDetails = {
  id: string
  orderNumber: string
  customerId: string
  customerName: string
  customerEmail: string
  totalAmount: number
  currency: string
  status: string
  failureReason?: string
  inventoryStatus: string
  inventoryReservationId?: string
  paymentStatus: string
  paymentReference?: string
  shippingStatus: string
  shipmentReference?: string
  items: Array<{
    productId: string
    productName: string
    unitPrice: number
    quantity: number
    lineTotal: number
  }>
  history: Array<{
    status: string
    failureReason?: string
    changedAtUtc: string
  }>
}

const apiBaseUrl = ((import.meta.env.VITE_ORDER_API_BASE_URL as string | undefined)?.replace(/\/$/, '')) || ''

function App() {
  const [orders, setOrders] = useState<OrderSummary[]>([])
  const [summary, setSummary] = useState<DashboardSummary | null>(null)
  const [selectedOrder, setSelectedOrder] = useState<OrderDetails | null>(null)
  const [selectedStatus, setSelectedStatus] = useState('All')
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    void loadDashboard('All')
  }, [])

  const filteredOrders = useMemo(() => {
    if (selectedStatus === 'All') {
      return orders
    }

    return orders.filter((order) => order.status === selectedStatus)
  }, [orders, selectedStatus])

  const failedOrders = useMemo(() => orders.filter((order) => order.status === 'Failed'), [orders])

  async function loadDashboard(status: string) {
    try {
      setIsLoading(true)
      setError(null)

      const [ordersResponse, summaryResponse] = await Promise.all([
        fetch(status === 'All' ? `${apiBaseUrl}/api/orders` : `${apiBaseUrl}/api/orders/status/${encodeURIComponent(status)}`),
        fetch(`${apiBaseUrl}/api/orders/dashboard/summary`),
      ])

      if (!ordersResponse.ok || !summaryResponse.ok) {
        throw new Error('Failed to load dashboard data from Order Management API.')
      }

      const ordersData = (await ordersResponse.json()) as OrderSummary[]
      const summaryData = (await summaryResponse.json()) as DashboardSummary
      setOrders(ordersData)
      setSummary(summaryData)

      if (selectedOrder) {
        await loadOrder(selectedOrder.id)
      }
    } catch (loadError) {
      setError(loadError instanceof Error ? loadError.message : 'Unknown dashboard error')
    } finally {
      setIsLoading(false)
    }
  }

  async function loadOrder(orderId: string) {
    const response = await fetch(`${apiBaseUrl}/api/orders/${orderId}`)
    if (!response.ok) {
      throw new Error('Failed to load order details.')
    }

    const details = (await response.json()) as OrderDetails
    setSelectedOrder(details)
  }

  async function handleStatusChange(nextStatus: string) {
    setSelectedStatus(nextStatus)
    await loadDashboard(nextStatus)
  }

  return (
    <div className="dashboard-shell">
      <header className="hero-band">
        <div>
          <p className="eyebrow">Admin Operations</p>
          <h1>Distributed Order Command Center</h1>
          <p className="hero-copy">
            Monitor order progression across inventory, payment, and shipping, isolate failures quickly,
            and inspect the full event-driven timeline for each checkout.
          </p>
        </div>
        <button className="refresh-button" onClick={() => void loadDashboard(selectedStatus)}>
          Refresh Dashboard
        </button>
      </header>

      {error && <div className="error-banner">{error}</div>}

      <section className="summary-grid">
        <SummaryCard label="Total Orders" value={summary?.totalOrders ?? 0} tone="sand" />
        <SummaryCard label="Completed" value={summary?.completedOrders ?? 0} tone="sage" />
        <SummaryCard label="Failed" value={summary?.failedOrders ?? 0} tone="ember" />
        <SummaryCard label="In Progress" value={summary?.pendingOrders ?? 0} tone="slate" />
      </section>

      <section className="content-grid">
        <div className="panel surface-panel">
          <div className="panel-header">
            <div>
              <p className="panel-kicker">Orders Dashboard</p>
              <h2>Operational order table</h2>
            </div>
            <select
              className="status-select"
              value={selectedStatus}
              onChange={(event) => void handleStatusChange(event.target.value)}
            >
              <option value="All">All statuses</option>
              <option value="Submitted">Submitted</option>
              <option value="InventoryPending">Inventory Pending</option>
              <option value="InventoryConfirmed">Inventory Confirmed</option>
              <option value="PaymentPending">Payment Pending</option>
              <option value="PaymentApproved">Payment Approved</option>
              <option value="ShippingPending">Shipping Pending</option>
              <option value="ShippingCreated">Shipping Created</option>
              <option value="Completed">Completed</option>
              <option value="Failed">Failed</option>
            </select>
          </div>

          {isLoading ? (
            <p>Loading orders...</p>
          ) : (
            <table className="orders-table">
              <thead>
                <tr>
                  <th>Order</th>
                  <th>Status</th>
                  <th>Total</th>
                  <th>Placed</th>
                  <th></th>
                </tr>
              </thead>
              <tbody>
                {filteredOrders.map((order) => (
                  <tr key={order.id}>
                    <td>
                      <strong>{order.orderNumber}</strong>
                      <div className="muted-text">{order.customerId}</div>
                    </td>
                    <td><span className={`status-chip status-${order.status.toLowerCase()}`}>{order.status}</span></td>
                    <td>{order.totalAmount.toLocaleString(undefined, { style: 'currency', currency: order.currency })}</td>
                    <td>{new Date(order.createdAtUtc).toLocaleString()}</td>
                    <td>
                      <button className="table-button" onClick={() => void loadOrder(order.id)}>
                        Inspect
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </div>

        <aside className="stack">
          <section className="panel slate-panel">
            <div className="panel-header compact">
              <div>
                <p className="panel-kicker">Failed Orders</p>
                <h2>Exceptions queue</h2>
              </div>
            </div>

            {failedOrders.length === 0 ? (
              <p>No failed orders right now.</p>
            ) : (
              <ul className="failed-list">
                {failedOrders.map((order) => (
                  <li key={order.id}>
                    <button className="failed-link" onClick={() => void loadOrder(order.id)}>
                      <span>{order.orderNumber}</span>
                      <small>{new Date(order.createdAtUtc).toLocaleString()}</small>
                    </button>
                  </li>
                ))}
              </ul>
            )}
          </section>

          <section className="panel surface-panel">
            <div className="panel-header compact">
              <div>
                <p className="panel-kicker">Order Details</p>
                <h2>Inventory, payment, shipping</h2>
              </div>
            </div>

            {!selectedOrder ? (
              <p>Select an order to view operational details.</p>
            ) : (
              <div className="details-stack">
                <div className="detail-row"><span>Customer</span><strong>{selectedOrder.customerName}</strong></div>
                <div className="detail-row"><span>Email</span><strong>{selectedOrder.customerEmail}</strong></div>
                <div className="detail-row"><span>Status</span><strong>{selectedOrder.status}</strong></div>
                <div className="detail-row"><span>Failure</span><strong>{selectedOrder.failureReason || 'None'}</strong></div>
                <div className="detail-row"><span>Inventory Result</span><strong>{selectedOrder.inventoryStatus}</strong></div>
                <div className="detail-row"><span>Reservation</span><strong>{selectedOrder.inventoryReservationId || 'Pending'}</strong></div>
                <div className="detail-row"><span>Payment Result</span><strong>{selectedOrder.paymentStatus}</strong></div>
                <div className="detail-row"><span>Payment Ref</span><strong>{selectedOrder.paymentReference || 'Pending'}</strong></div>
                <div className="detail-row"><span>Shipping Result</span><strong>{selectedOrder.shippingStatus}</strong></div>
                <div className="detail-row"><span>Shipment Ref</span><strong>{selectedOrder.shipmentReference || 'Pending'}</strong></div>

                <div>
                  <h3>Line Items</h3>
                  <ul className="item-list">
                    {selectedOrder.items.map((item) => (
                      <li key={item.productId}>
                        <span>{item.productName} x {item.quantity}</span>
                        <strong>{item.lineTotal.toLocaleString(undefined, { style: 'currency', currency: selectedOrder.currency })}</strong>
                      </li>
                    ))}
                  </ul>
                </div>

                <div>
                  <h3>Timeline</h3>
                  <ul className="timeline-list">
                    {selectedOrder.history.map((step, index) => (
                      <li key={`${step.status}-${index}`}>
                        <div>
                          <strong>{step.status}</strong>
                          <p>{step.failureReason || 'Step completed without failure.'}</p>
                        </div>
                        <span>{new Date(step.changedAtUtc).toLocaleString()}</span>
                      </li>
                    ))}
                  </ul>
                </div>
              </div>
            )}
          </section>
        </aside>
      </section>
    </div>
  )
}

function SummaryCard({ label, value, tone }: { label: string; value: number; tone: string }) {
  return (
    <article className={`summary-card summary-${tone}`}>
      <span>{label}</span>
      <strong>{value}</strong>
    </article>
  )
}

export default App
