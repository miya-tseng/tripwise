import type { TravelLeg, TravelMode } from '@/types/travel'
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
