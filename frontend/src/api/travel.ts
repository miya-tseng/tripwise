import type { Place } from '@/types/place'
import type { ActivityStart, BestRoute, TravelLeg, TravelMode } from '@/types/travel'
import { jsonBody, request } from './http'

export async function fetchTravel(tripId: string): Promise<TravelLeg[]> {
  const response = await request(`/api/trips/${tripId}/travel`)
  return response.json()
}

export async function setArrivalMode(
  tripId: string,
  activityId: string,
  mode: TravelMode | null,
): Promise<void> {
  await request(
    `/api/trips/${tripId}/activities/${activityId}/arrival-mode`,
    jsonBody('PUT', { mode }),
  )
}

export async function proposeBestRoute(tripId: string, date: string): Promise<BestRoute> {
  const response = await request(`/api/trips/${tripId}/days/${date}/best-route`, { method: 'POST' })
  return response.json()
}

export async function setDayTimes(
  tripId: string,
  date: string,
  startTimes: ActivityStart[],
): Promise<void> {
  await request(`/api/trips/${tripId}/days/${date}/times`, jsonBody('PUT', { startTimes }))
}

export interface LinkedPlaces {
  linked: { activityId: string; activityName: string; place: Place }[]
  notFound: string[]
}

export async function linkPlaces(tripId: string): Promise<LinkedPlaces> {
  const response = await request(`/api/trips/${tripId}/activities/link-places`, { method: 'POST' })
  return response.json()
}
