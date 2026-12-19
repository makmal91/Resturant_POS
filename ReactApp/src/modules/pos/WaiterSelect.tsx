import React, { useEffect, useState } from 'react'
import apiClient from '../../services/api'

export interface WaiterOption {
  id: number
  name: string
}

interface WaiterSelectProps {
  branchId: number
  value: number
  onChange: (waiterId: number, waiterName: string) => void
  className?: string
  required?: boolean
}

/** Loads branch users for restaurant waiter assignment. */
const WaiterSelect: React.FC<WaiterSelectProps> = ({
  branchId,
  value,
  onChange,
  className = '',
  required = false,
}) => {
  const [waiters, setWaiters] = useState<WaiterOption[]>([])
  const [loading, setLoading] = useState(false)

  useEffect(() => {
    if (branchId <= 0) {
      setWaiters([])
      return
    }

    let cancelled = false
    setLoading(true)
    void (async () => {
      try {
        const res = await apiClient.get('/users', {
          params: { branchId, page: 1, pageSize: 100 },
          headers: { 'X-Branch-Id': String(branchId) },
        })
        const rows = (res.data as { data?: Record<string, unknown>[] })?.data ?? []
        if (cancelled) return
        setWaiters(
          rows
            .map((u) => ({
              id: Number(u.id ?? u.Id ?? 0),
              name: String(u.fullName ?? u.FullName ?? u.username ?? u.Username ?? '').trim(),
            }))
            .filter((u) => u.id > 0 && u.name),
        )
      } catch {
        if (!cancelled) setWaiters([])
      } finally {
        if (!cancelled) setLoading(false)
      }
    })()

    return () => {
      cancelled = true
    }
  }, [branchId])

  return (
    <select
      value={value}
      disabled={loading}
      required={required}
      onChange={(e) => {
        const id = Number(e.target.value) || 0
        const name = waiters.find((w) => w.id === id)?.name ?? ''
        onChange(id, name)
      }}
      className={
        className ||
        'w-full rounded-lg border border-gray-300 bg-white px-3 py-2 text-sm focus:border-blue-500 focus:outline-none'
      }
    >
      <option value={0}>{loading ? 'Loading waiters…' : 'Select waiter'}</option>
      {waiters.map((w) => (
        <option key={w.id} value={w.id}>
          {w.name}
        </option>
      ))}
    </select>
  )
}

export default WaiterSelect
