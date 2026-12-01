import type { PlanChange, PlannerMessage, PlanReply, PlanRequest, PlanTrip } from '@/types/planner'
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

function conversationUrl(tripId: string | null): string {
  return tripId ? `/api/trips/${tripId}/planner/conversation` : '/api/planner/conversation'
}

export async function fetchConversation(tripId: string | null): Promise<PlannerMessage[]> {
  const response = await request(conversationUrl(tripId))
  const conversation: { messages: PlannerMessage[] } = await response.json()
  return conversation.messages
}

export async function saveConversation(
  tripId: string | null,
  messages: PlannerMessage[],
): Promise<void> {
  await request(conversationUrl(tripId), jsonBody('PUT', { messages }))
}
