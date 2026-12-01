import type { Place } from './place'

export type AlternativeReason = 'Closed' | 'Raining' | 'Other'

export const ALTERNATIVE_REASONS: AlternativeReason[] = ['Closed', 'Raining', 'Other']

export interface Alternative {
  place: Place
  distanceMeters: number
  rating: number | null
  ratingCount: number | null
  openAtActivityTime: boolean | null
}
