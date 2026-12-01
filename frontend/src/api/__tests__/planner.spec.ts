import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { fetchConversation, saveConversation } from '../planner'

describe('planner conversation api', () => {
  const fetchMock = vi.fn<typeof fetch>()

  beforeEach(() => {
    vi.stubGlobal('fetch', fetchMock)
  })

  afterEach(() => {
    fetchMock.mockReset()
    vi.unstubAllGlobals()
  })

  it('loads the chat of a trip', async () => {
    fetchMock.mockResolvedValue(Response.json({ messages: [{ role: 'User', text: 'Hi' }] }))

    const messages = await fetchConversation('trip-1')

    expect(fetchMock).toHaveBeenCalledWith('/api/trips/trip-1/planner/conversation')
    expect(messages).toEqual([{ role: 'User', text: 'Hi' }])
  })

  it('loads the new trip chat without a trip', async () => {
    fetchMock.mockResolvedValue(Response.json({ messages: [] }))

    await fetchConversation(null)

    expect(fetchMock).toHaveBeenCalledWith('/api/planner/conversation')
  })

  it('saves the chat with PUT', async () => {
    fetchMock.mockResolvedValue(new Response(null, { status: 204 }))

    await saveConversation('trip-1', [{ role: 'Assistant', text: 'Done.' }])

    const [url, init] = fetchMock.mock.lastCall!
    expect(url).toBe('/api/trips/trip-1/planner/conversation')
    expect(init?.method).toBe('PUT')
    expect(JSON.parse(String(init?.body))).toEqual({
      messages: [{ role: 'Assistant', text: 'Done.' }],
    })
  })
})
