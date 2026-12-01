export type TravelMode = 'Transit' | 'Walk' | 'Drive'

export const TRAVEL_MODES: TravelMode[] = ['Transit', 'Walk', 'Drive']

export const DEFAULT_TRAVEL_MODE: TravelMode = 'Transit'

export interface TravelLeg {
  fromActivityId: string | null
  toActivityId: string | null
  fromStayId?: string | null
  toStayId?: string | null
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

export type BestRouteOutcome = 'Shorter' | 'AlreadyBest' | 'TooFewPlaces' | 'DoesNotFit'

export interface RoutedActivity {
  activityId: string
  name: string
  startTime: string
  endTime: string
  fixed: boolean
  moved: boolean
}

export interface BestRoute {
  date: string
  outcome: BestRouteOutcome
  currentTravelMinutes: number
  proposedTravelMinutes: number
  savedMinutes: number
  activities: RoutedActivity[]
}

export interface ActivityStart {
  activityId: string
  startTime: string
}
