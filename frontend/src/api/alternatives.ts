import type { GeoPoint } from '@/types/place'
import type { Activity } from '@/types/activity'
import type { Alternative, AlternativeReason } from '@/types/alternative'
import { jsonBody, request } from './http'

function activityUrl(tripId: string, activityId: string): string {
  return `/api/trips/${tripId}/activities/${activityId}`
}

export async function fetchAlternatives(
  tripId: string,
  activityId: string,
  reason: AlternativeReason,
): Promise<Alternative[]> {
  const params = new URLSearchParams({ reason })
  const response = await request(`${activityUrl(tripId, activityId)}/alternatives?${params}`)
  return response.json()
}

export async function replaceActivityPlace(
  tripId: string,
  activityId: string,
  placeId: string,
): Promise<Activity> {
  const response = await request(
    `${activityUrl(tripId, activityId)}/place`,
    jsonBody('PUT', { placeId }),
  )
  return response.json()
}

export async function fetchAlternativeCenter(
  tripId: string,
  activityId: string,
): Promise<GeoPoint | null> {
  const response = await request(
    `/api/trips/${tripId}/activities/${activityId}/alternatives/center`,
  )
  return response.status === 204 ? null : response.json()
}
