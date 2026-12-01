import { t } from '@/i18n'

export type TripSection = 'itinerary' | 'overview' | 'checklist'

export interface TripNavItem {
  section: TripSection
  icon: string
  routeName: string
}

export const TRIP_NAV: TripNavItem[] = [
  { section: 'itinerary', icon: '🗓', routeName: 'trip-schedule' },
  { section: 'overview', icon: '📊', routeName: 'trip-overview' },
  { section: 'checklist', icon: '✅', routeName: 'trip-checklist' },
]

export function tripSectionLabel(section: TripSection): string {
  return t(`nav.sections.${section}`)
}

export function sectionOfRoute(routeName: unknown): TripSection | null {
  return TRIP_NAV.find((item) => item.routeName === routeName)?.section ?? null
}

export function tripRoute(section: TripSection, tripId: string) {
  const item = TRIP_NAV.find((entry) => entry.section === section)!
  return { name: item.routeName, params: { id: tripId } }
}
