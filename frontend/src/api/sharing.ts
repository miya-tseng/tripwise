import type {
  AcceptedInvite,
  InvitePreview,
  MemberRole,
  TripAccessInfo,
  TripInvite,
  TripMember,
} from '@/types/sharing'
import { jsonBody, request } from './http'

const NO_CONTENT = 204

function tripUrl(tripId: string): string {
  return `/api/trips/${tripId}`
}

export async function fetchTripAccess(tripId: string): Promise<TripAccessInfo> {
  const response = await request(`${tripUrl(tripId)}/access`)
  return response.json()
}

export async function fetchMembers(tripId: string): Promise<TripMember[]> {
  const response = await request(`${tripUrl(tripId)}/members`)
  return response.json()
}

export async function changeMemberRole(
  tripId: string,
  userId: string,
  role: MemberRole,
): Promise<void> {
  await request(`${tripUrl(tripId)}/members/${userId}`, jsonBody('PUT', { role }))
}

export async function removeMember(tripId: string, userId: string): Promise<void> {
  await request(`${tripUrl(tripId)}/members/${userId}`, { method: 'DELETE' })
}

export async function fetchInvite(tripId: string): Promise<TripInvite | null> {
  const response = await request(`${tripUrl(tripId)}/invite`)
  return response.status === NO_CONTENT ? null : response.json()
}

export async function createInvite(tripId: string, role: MemberRole): Promise<TripInvite> {
  const response = await request(`${tripUrl(tripId)}/invite`, jsonBody('POST', { role }))
  return response.json()
}

export async function turnOffInvite(tripId: string): Promise<void> {
  await request(`${tripUrl(tripId)}/invite`, { method: 'DELETE' })
}

export async function fetchInvitePreview(token: string): Promise<InvitePreview> {
  const response = await request(`/api/invites/${encodeURIComponent(token)}`)
  return response.json()
}

export async function acceptInvite(token: string): Promise<AcceptedInvite> {
  const response = await request(`/api/invites/${encodeURIComponent(token)}/accept`, {
    method: 'POST',
  })
  return response.json()
}

export function inviteUrl(token: string): string {
  return `${window.location.origin}/join/${token}`
}
