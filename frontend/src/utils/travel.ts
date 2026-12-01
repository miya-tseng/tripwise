import { t } from '@/i18n'
import type { TravelLeg, TravelMode } from '@/types/travel'

export const TRAVEL_ICONS: Record<TravelMode, string> = {
  Transit: '🚇',
  Walk: '🚶',
  Drive: '🚗',
}

export function formatDuration(minutes: number): string {
  if (minutes < 60) {
    return t('schedule.travel.minutes', { n: minutes })
  }

  const hours = Math.floor(minutes / 60)
  const rest = minutes % 60
  return rest === 0
    ? t('schedule.travel.hours', { n: hours })
    : t('schedule.travel.hoursMinutes', { hours, minutes: rest })
}

export function formatDistance(meters: number): string {
  return meters < 1000
    ? t('schedule.travel.meters', { n: Math.round(meters / 10) * 10 })
    : t('schedule.travel.kilometers', { n: (meters / 1000).toFixed(1) })
}

export function legSummary(leg: TravelLeg): string {
  const parts = [formatDuration(leg.durationMinutes), formatDistance(leg.distanceMeters)]

  if (leg.mode === 'Transit' && leg.transfers > 0) {
    parts.push(t('schedule.travel.transfers', leg.transfers))
  }

  return parts.join(' · ')
}

export function legsByDestination(legs: TravelLeg[]): Record<string, TravelLeg> {
  return Object.fromEntries(
    legs.flatMap((leg) => (leg.toActivityId ? [[leg.toActivityId, leg] as const] : [])),
  )
}

export function returnLegsByDate(legs: TravelLeg[]): Record<string, TravelLeg> {
  return Object.fromEntries(legs.flatMap((leg) => (leg.toStayId ? [[leg.date, leg] as const] : [])))
}
