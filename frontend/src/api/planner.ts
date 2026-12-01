import type { PlanChange, PlanReply, PlanRequest, PlanTrip } from '@/types/planner'
import type { Trip } from '@/types/trip'
import { jsonBody, request } from './http'

export async function sendPlannerMessage(tripId: string, input: PlanRequest): Promise<PlanReply> {
  const response = await request(`/api/trips/${tripId}/planner/messages`, jsonBody('POST', input))
  return response.json()
}

export async function applyPlan(tripId: string, changes: PlanChange[]): Promise<void> {
  await request(`/api/trips/${tripId}/planner/apply`, jsonBody('POST', { changes }))
}

export async function sendNewTripPlannerMessage(input: PlanRequest): Promise<PlanReply> {
  const response = await request('/api/planner/messages', jsonBody('POST', input))
  return response.json()
}

export async function createPlannedTrip(trip: PlanTrip, changes: PlanChange[]): Promise<Trip> {
  const response = await request('/api/planner/trips', jsonBody('POST', { trip, changes }))
  return response.json()
}
