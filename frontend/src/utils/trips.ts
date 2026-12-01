import { t } from '@/i18n'
import { dateFormat } from '@/i18n/format'
import type { Trip } from '@/types/trip'
import { countDays } from '@/utils/date'

export type TripPhase = 'ongoing' | 'upcoming' | 'past'

export interface TripGroups {
  ongoing: Trip[]
  upcoming: Trip[]
  past: Trip[]
}

export function todayIso(now: Date = new Date()): string {
  const month = String(now.getMonth() + 1).padStart(2, '0')
  const day = String(now.getDate()).padStart(2, '0')
  return `${now.getFullYear()}-${month}-${day}`
}

export function tripPhase(trip: Trip, today: string): TripPhase {
  if (trip.endDate < today) {
    return 'past'
  }

  return trip.startDate > today ? 'upcoming' : 'ongoing'
}

export function groupTrips(trips: Trip[], today: string): TripGroups {
  const groups: TripGroups = { ongoing: [], upcoming: [], past: [] }

  for (const trip of trips) {
    groups[tripPhase(trip, today)].push(trip)
  }

  groups.ongoing.sort((a, b) => a.startDate.localeCompare(b.startDate))
  groups.upcoming.sort((a, b) => a.startDate.localeCompare(b.startDate))
  groups.past.sort((a, b) => b.endDate.localeCompare(a.endDate))
  return groups
}

export function currentDayNumber(trip: Trip, today: string): number {
  return countDays(trip.startDate, today)
}

export function progressLabel(trip: Trip, today: string): string {
  return t('trips.progress', { day: currentDayNumber(trip, today), total: trip.days })
}

export function countdownLabel(trip: Trip, today: string): string {
  const days = countDays(today, trip.startDate) - 1

  if (days === 1) {
    return t('trips.countdown.tomorrow')
  }

  if (days < 14) {
    return t('trips.countdown.days', { n: days })
  }

  if (days < 60) {
    return t('trips.countdown.weeks', { n: Math.floor(days / 7) })
  }

  return t('trips.countdown.months', { n: Math.round(days / 30) })
}

export function daysLabel(days: number): string {
  return t('trips.days', days)
}

export interface MonthGroup {
  key: string
  label: string
  trips: Trip[]
}

const MONTH_GROUP: Intl.DateTimeFormatOptions = {
  month: 'short',
  year: 'numeric',
  timeZone: 'UTC',
}

export function groupByMonth(trips: Trip[]): MonthGroup[] {
  const groups = new Map<string, Trip[]>()

  for (const trip of trips) {
    const key = trip.startDate.slice(0, 7)
    groups.set(key, [...(groups.get(key) ?? []), trip])
  }

  return [...groups.entries()].map(([key, items]) => ({
    key,
    label: dateFormat(MONTH_GROUP).format(new Date(`${key}-01T00:00:00Z`)),
    trips: items,
  }))
}

export function searchTrips(trips: Trip[], query: string): Trip[] {
  const words = query.trim().toLowerCase().split(/\s+/).filter(Boolean)

  if (words.length === 0) {
    return trips
  }

  return trips.filter((trip) => {
    const text = [trip.name, trip.destination?.name ?? '', trip.destination?.address ?? '']
      .join(' ')
      .toLowerCase()
    return words.every((word) => text.includes(word))
  })
}
