import type { ActivityCategory } from './activity'
import type { Place } from './place'

export type PlanChangeKind = 'Add' | 'Move' | 'Remove'

export interface PlanChange {
  kind: PlanChangeKind
  ref: string
  name: string
  place: Place | null
  date: string
  startTime: string
  endTime: string
  fromDate: string | null
  fromStartTime: string | null
  category: ActivityCategory
  cost: number
  currency: string
}

export type PlannerRole = 'User' | 'Assistant'

export interface PlannerMessage {
  role: PlannerRole
  text: string
}

export interface PlanTrip {
  name: string
  destination: Place | null
  startDate: string
  endDate: string
}

export type PlannerPage = 'Home' | 'Trips' | 'Itinerary' | 'Overview' | 'Checklist'

export interface PlanRequest {
  message: string
  history: PlannerMessage[]
  page?: PlannerPage
  locale?: string
  trip?: PlanTrip | null
  changes: PlanChange[]
}

export interface PlanReply {
  message: string
  trip: PlanTrip | null
  changes: PlanChange[]
}

export const MAX_PLANNER_MESSAGE_LENGTH = 2000
export const MAX_PLANNER_HISTORY = 30
