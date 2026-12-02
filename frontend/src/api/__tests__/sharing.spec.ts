import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { googleSignInUrl } from '../auth'
import {
  acceptInvite,
  changeMemberRole,
  createInvite,
  fetchInvite,
  fetchInvitePreview,
  inviteUrl,
  removeMember,
} from '../sharing'

function jsonResponse(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })
}

describe('sharing api', () => {
  const fetchMock = vi.fn<typeof fetch>()

  beforeEach(() => {
    vi.stubGlobal('fetch', fetchMock)
  })

  afterEach(() => {
    fetchMock.mockReset()
    vi.unstubAllGlobals()
  })

  it('returns no invite when the trip has no active link', async () => {
    fetchMock.mockResolvedValue(new Response(null, { status: 204 }))

    await expect(fetchInvite('trip-1')).resolves.toBeNull()
    expect(fetchMock).toHaveBeenCalledWith('/api/trips/trip-1/invite')
  })

  it('returns the active invite', async () => {
    fetchMock.mockResolvedValue(jsonResponse({ token: 'tok', role: 'Editor' }))

    await expect(fetchInvite('trip-1')).resolves.toEqual({ token: 'tok', role: 'Editor' })
  })

  it('creates an invite with the chosen role', async () => {
    fetchMock.mockResolvedValue(jsonResponse({ token: 'tok', role: 'Viewer' }))

    await createInvite('trip-1', 'Viewer')

    const [url, init] = fetchMock.mock.calls[0]!
    expect(url).toBe('/api/trips/trip-1/invite')
    expect(init?.method).toBe('POST')
    expect(JSON.parse(init?.body as string)).toEqual({ role: 'Viewer' })
  })

  it('changes and removes members', async () => {
    fetchMock.mockResolvedValue(new Response(null, { status: 204 }))

    await changeMemberRole('trip-1', 'u2', 'Editor')
    await removeMember('trip-1', 'u2')

    expect(fetchMock.mock.calls[0]![0]).toBe('/api/trips/trip-1/members/u2')
    expect(fetchMock.mock.calls[0]![1]?.method).toBe('PUT')
    expect(fetchMock.mock.calls[1]![1]?.method).toBe('DELETE')
  })

  it('reads and accepts an invite', async () => {
    fetchMock.mockResolvedValueOnce(
      jsonResponse({
        tripId: 'trip-1',
        tripName: 'Kyoto',
        startDate: '2026-11-20',
        endDate: '2026-11-22',
        role: 'Viewer',
      }),
    )
    fetchMock.mockResolvedValueOnce(jsonResponse({ tripId: 'trip-1', role: 'Viewer' }))

    await expect(fetchInvitePreview('tok')).resolves.toMatchObject({ tripName: 'Kyoto' })
    await expect(acceptInvite('tok')).resolves.toEqual({ tripId: 'trip-1', role: 'Viewer' })
    expect(fetchMock.mock.calls[1]![0]).toBe('/api/invites/tok/accept')
  })

  it('reports an invite that no longer works', async () => {
    fetchMock.mockResolvedValue(jsonResponse({ code: 'inviteNotFound' }, 404))

    await expect(fetchInvitePreview('gone')).rejects.toMatchObject({
      status: 404,
      code: 'inviteNotFound',
    })
  })

  it('builds the links shown to people', () => {
    expect(inviteUrl('tok')).toBe(`${window.location.origin}/join/tok`)
    expect(googleSignInUrl('/trips/a?day=2')).toBe(
      '/api/auth/google?returnUrl=%2Ftrips%2Fa%3Fday%3D2',
    )
  })
})
