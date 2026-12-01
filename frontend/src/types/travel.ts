export type TravelMode = 'Transit' | 'Walk' | 'Drive'

export const TRAVEL_MODES: TravelMode[] = ['Transit', 'Walk', 'Drive']

export const DEFAULT_TRAVEL_MODE: TravelMode = 'Transit'

export interface TravelLeg {
  fromActivityId: string
  toActivityId: string
  date: string
  mode: TravelMode
  modeChosen: boolean
  found: boolean
  distanceMeters: number
  durationMinutes: number
  transfers: number
  gapMinutes: number
  notEnoughTime: boolean
}
