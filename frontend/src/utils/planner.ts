import type { PlanChange, PlanTrip } from '@/types/planner'
import { countDays, formatDateRange } from './date'
import { formatCurrency } from './money'
import { formatTime } from './schedule'

export interface PlanChangeView {
  icon: string
  verb: string
  title: string
  detail: string
}

function dayLabel(tripStart: string, date: string): string {
  return `Day ${countDays(tripStart, date)}`
}

function slot(tripStart: string, date: string, start: string, end?: string): string {
  const time = end ? `${formatTime(start)}–${formatTime(end)}` : formatTime(start)
  return `${dayLabel(tripStart, date)} · ${time}`
}

export function planChangeView(change: PlanChange, tripStart: string): PlanChangeView {
  switch (change.kind) {
    case 'Add':
      return {
        icon: '+',
        verb: 'Add',
        title: change.name,
        detail: [
          slot(tripStart, change.date, change.startTime, change.endTime),
          change.cost > 0 ? formatCurrency(change.cost, change.currency) : null,
        ]
          .filter(Boolean)
          .join(' · '),
      }
    case 'Move':
      return {
        icon: '↔',
        verb: 'Move',
        title: change.name,
        detail:
          change.fromDate && change.fromStartTime
            ? `${slot(tripStart, change.fromDate, change.fromStartTime)} → ${slot(tripStart, change.date, change.startTime, change.endTime)}`
            : slot(tripStart, change.date, change.startTime, change.endTime),
      }
    case 'Remove':
      return {
        icon: '−',
        verb: 'Remove',
        title: change.name,
        detail: slot(tripStart, change.date, change.startTime, change.endTime),
      }
  }
}

export function planTripSummary(trip: PlanTrip): string {
  const days = countDays(trip.startDate, trip.endDate)
  const place = trip.destination ? `${trip.destination.name} · ` : ''
  return `${place}${formatDateRange(trip.startDate, trip.endDate)} · ${days} ${days === 1 ? 'day' : 'days'}`
}

export function sortedChanges(changes: PlanChange[]): PlanChange[] {
  return [...changes].sort(
    (a, b) => a.date.localeCompare(b.date) || a.startTime.localeCompare(b.startTime),
  )
}

export function changesLabel(count: number): string {
  return count === 1 ? '1 change' : `${count} changes`
}
