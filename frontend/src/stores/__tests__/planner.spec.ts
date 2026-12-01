import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import {
  applyPlan,
  createPlannedTrip,
  fetchConversation,
  saveConversation,
  sendNewTripPlannerMessage,
  sendPlannerMessage,
} from '@/api/planner'
import { ApiError } from '@/api/http'
import type { PlanChange, PlannerMessage, PlanReply, PlanTrip } from '@/types/planner'
import type { Trip } from '@/types/trip'
import { usePlannerStore } from '../planner'

vi.mock('@/api/planner')

const sensoJi: PlanChange = {
  kind: 'Add',
  ref: 'new-1',
  name: 'Senso-ji',
  place: null,
  date: '2026-12-01',
  startTime: '09:30:00',
  endTime: '11:00:00',
  fromDate: null,
  fromStartTime: null,
  category: 'Sightseeing',
  cost: 0,
  currency: 'TWD',
}

const kyoto: PlanTrip = {
  name: 'Kyoto',
  destination: null,
  startDate: '2026-12-10',
  endDate: '2026-12-12',
}

function reply(
  message: string,
  changes: PlanChange[] = [],
  trip: PlanTrip | null = null,
): PlanReply {
  return { message, changes, trip }
}

describe('planner store', () => {
  let savedChats: Map<string, PlannerMessage[]>

  beforeEach(() => {
    setActivePinia(createPinia())
    vi.resetAllMocks()
    savedChats = new Map()
    vi.mocked(fetchConversation).mockImplementation(async (tripId) => [
      ...(savedChats.get(tripId ?? 'new-trip') ?? []),
    ])
    vi.mocked(saveConversation).mockImplementation(async (tripId, messages) => {
      savedChats.set(tripId ?? 'new-trip', [...messages])
    })
  })

  describe('keeping conversations', () => {
    it('keeps a conversation and proposal for each trip', async () => {
      vi.mocked(sendPlannerMessage).mockResolvedValue(reply('Added.', [sensoJi]))
      const store = usePlannerStore()
      await store.open('tokyo')
      await store.send('Add Senso-ji')

      await store.open('kyoto')
      expect(store.messages).toEqual([])
      expect(store.changes).toEqual([])

      await store.open('tokyo')
      expect(store.messages.map((message) => message.text)).toEqual(['Add Senso-ji', 'Added.'])
      expect(store.changes).toEqual([sensoJi])
    })

    it('saves the conversation on the server', async () => {
      vi.mocked(sendPlannerMessage).mockResolvedValue(reply('Added.'))
      const store = usePlannerStore()
      await store.open('tokyo')
      await store.send('Add Senso-ji')

      expect(saveConversation).toHaveBeenLastCalledWith('tokyo', [
        { role: 'User', text: 'Add Senso-ji' },
        { role: 'Assistant', text: 'Added.' },
      ])
    })

    it('loads the saved conversation on another device', async () => {
      savedChats.set('tokyo', [
        { role: 'User', text: 'Add Senso-ji' },
        { role: 'Assistant', text: 'Added.' },
      ])
      const store = usePlannerStore()

      await store.open('tokyo')

      expect(store.messages.map((message) => message.text)).toEqual(['Add Senso-ji', 'Added.'])
    })

    it('still works when the saved conversation cannot be loaded', async () => {
      vi.mocked(fetchConversation).mockRejectedValue(new ApiError('down', 502))
      const store = usePlannerStore()

      await store.open('tokyo')

      expect(store.messages).toEqual([])
      expect(store.error).toBeNull()
    })

    it('forgets the conversation when starting over', async () => {
      vi.mocked(sendPlannerMessage).mockResolvedValue(reply('Added.'))
      const store = usePlannerStore()
      await store.open('tokyo')
      await store.send('Add Senso-ji')

      store.startOver()

      expect(saveConversation).toHaveBeenLastCalledWith('tokyo', [])
    })

    it('keeps a reply with the trip it was asked on', async () => {
      let answer: (value: PlanReply) => void = () => undefined
      vi.mocked(sendPlannerMessage).mockReturnValue(new Promise((resolve) => (answer = resolve)))
      const store = usePlannerStore()
      await store.open('tokyo')

      const sending = store.send('Add Senso-ji')
      await store.open('kyoto')
      answer(reply('Added.'))
      await sending

      expect(store.messages).toEqual([])
      expect(savedChats.get('tokyo')?.map((message) => message.text)).toEqual([
        'Add Senso-ji',
        'Added.',
      ])
    })

    it('sends only the recent part of a long conversation', async () => {
      vi.mocked(sendPlannerMessage).mockResolvedValue(reply('ok'))
      const store = usePlannerStore()
      store.open('tokyo')

      for (let index = 0; index < 20; index++) {
        await store.send(`message ${index}`)
      }

      const history = vi.mocked(sendPlannerMessage).mock.lastCall![1].history
      expect(history).toHaveLength(30)
      expect(history[0]).toEqual({ role: 'User', text: 'message 4' })
    })
  })

  describe('for a trip', () => {
    it('sends the message with the history and the pending changes', async () => {
      vi.mocked(sendPlannerMessage)
        .mockResolvedValueOnce(reply('加了一間寺廟。', [sensoJi]))
        .mockResolvedValueOnce(reply('還要什麼？', [sensoJi]))
      const store = usePlannerStore()
      store.open('tokyo-id')

      await store.send('  A temple  ')
      await store.send('Thanks')

      expect(sendPlannerMessage).toHaveBeenNthCalledWith(1, 'tokyo-id', {
        message: 'A temple',
        page: 'Home',
        locale: 'en',
        history: [],
        changes: [],
      })
      expect(sendPlannerMessage).toHaveBeenNthCalledWith(2, 'tokyo-id', {
        message: 'Thanks',
        page: 'Home',
        locale: 'en',
        history: [
          { role: 'User', text: 'A temple' },
          { role: 'Assistant', text: '加了一間寺廟。' },
        ],
        changes: [sensoJi],
      })
      expect(store.messages).toHaveLength(4)
      expect(store.changes).toEqual([sensoJi])
      expect(store.trip).toBeNull()
    })

    it('tells the planner which page is open', async () => {
      vi.mocked(sendPlannerMessage).mockResolvedValue(reply('Blue is activities.'))
      const store = usePlannerStore()
      store.open('tokyo-id')
      store.setPage('Overview')

      await store.send('What does this chart mean?')

      expect(vi.mocked(sendPlannerMessage).mock.calls[0]![1].page).toBe('Overview')
    })

    it('counts applied plans so pages can reload', async () => {
      vi.mocked(sendPlannerMessage).mockResolvedValue(reply('好了。', [sensoJi]))
      vi.mocked(applyPlan).mockResolvedValue()
      const store = usePlannerStore()
      store.open('tokyo-id')
      await store.send('Temple')

      await store.apply()

      expect(store.appliedCount).toBe(1)
    })

    it('shows the message while waiting for the reply', async () => {
      let resolve: (value: PlanReply) => void = () => {}
      vi.mocked(sendPlannerMessage).mockReturnValue(new Promise((done) => (resolve = done)))
      const store = usePlannerStore()
      store.open('tokyo-id')

      const sending = store.send('Hi')

      expect(store.sending).toBe(true)
      expect(store.messages).toEqual([{ role: 'User', text: 'Hi' }])
      resolve(reply('Hello'))
      await sending
      expect(store.sending).toBe(false)
    })

    it('takes the message back and shows the error when sending fails', async () => {
      vi.mocked(sendPlannerMessage).mockRejectedValue(
        new ApiError('The AI planner is unavailable.', 502),
      )
      const store = usePlannerStore()
      store.open('tokyo-id')

      const sent = await store.send('Hi')

      expect(sent).toBe(false)
      expect(store.messages).toEqual([])
      expect(store.error).toBe('The AI planner is unavailable.')
    })

    it('ignores empty messages', async () => {
      const store = usePlannerStore()
      store.open('tokyo-id')

      expect(await store.send('   ')).toBe(false)
      expect(sendPlannerMessage).not.toHaveBeenCalled()
    })

    it('applies the changes and says so', async () => {
      vi.mocked(sendPlannerMessage).mockResolvedValue(reply('好了。', [sensoJi]))
      vi.mocked(applyPlan).mockResolvedValue()
      const store = usePlannerStore()
      store.open('tokyo-id')
      await store.send('Temple')

      const result = await store.apply()

      expect(result).toEqual({ applied: true, createdTripId: null })
      expect(applyPlan).toHaveBeenCalledWith('tokyo-id', [sensoJi])
      expect(store.changes).toEqual([])
      expect(store.messages.at(-1)).toEqual({
        role: 'Assistant',
        text: 'Applied 1 change to your trip.',
      })
    })

    it('keeps the changes when applying fails', async () => {
      vi.mocked(sendPlannerMessage).mockResolvedValue(reply('好了。', [sensoJi]))
      vi.mocked(applyPlan).mockRejectedValue(new ApiError('It overlaps.', 409))
      const store = usePlannerStore()
      store.open('tokyo-id')
      await store.send('Temple')

      expect((await store.apply()).applied).toBe(false)
      expect(store.changes).toEqual([sensoJi])
      expect(store.error).toBe('It overlaps.')
    })
  })

  describe('for a new trip', () => {
    it('sends the proposed trip back with each message', async () => {
      vi.mocked(sendNewTripPlannerMessage)
        .mockResolvedValueOnce(reply('京都三天排好了。', [sensoJi], kyoto))
        .mockResolvedValueOnce(reply('好。', [sensoJi], kyoto))
      const store = usePlannerStore()
      store.open(null)

      await store.send('12 月去京都三天')
      await store.send('謝謝')

      expect(store.isNewTrip).toBe(true)
      expect(sendNewTripPlannerMessage).toHaveBeenNthCalledWith(1, {
        message: '12 月去京都三天',
        page: 'Home',
        locale: 'en',
        history: [],
        trip: null,
        changes: [],
      })
      expect(vi.mocked(sendNewTripPlannerMessage).mock.calls[1]![0].trip).toEqual(kyoto)
      expect(store.trip).toEqual(kyoto)
      expect(store.hasProposal).toBe(true)
    })

    it('creates the trip and keeps the chat going on it', async () => {
      vi.mocked(sendNewTripPlannerMessage).mockResolvedValue(reply('好了。', [sensoJi], kyoto))
      vi.mocked(createPlannedTrip).mockResolvedValue({ id: 'kyoto-id', name: 'Kyoto' } as Trip)
      const store = usePlannerStore()
      store.open(null)
      await store.send('京都')

      const result = await store.apply()
      store.open('kyoto-id')

      expect(createPlannedTrip).toHaveBeenCalledWith(kyoto, [sensoJi])
      expect(result).toEqual({ applied: true, createdTripId: 'kyoto-id' })
      expect(store.tripId).toBe('kyoto-id')
      expect(store.messages.map((message) => message.text)).toEqual([
        '京都',
        '好了。',
        'Created "Kyoto". Ask me to change anything in it.',
      ])
      expect(store.trip).toBeNull()
      expect(store.changes).toEqual([])
    })

    it('does nothing to apply without a proposed trip', async () => {
      const store = usePlannerStore()
      store.open(null)

      expect(await store.apply()).toEqual({ applied: false, createdTripId: null })
      expect(createPlannedTrip).not.toHaveBeenCalled()
    })
  })

  it('keeps each chat until another place is opened', async () => {
    vi.mocked(sendPlannerMessage).mockResolvedValue(reply('好了。', [sensoJi]))
    const store = usePlannerStore()
    store.open('tokyo-id')
    await store.send('Temple')

    store.open('tokyo-id')
    expect(store.messages).toHaveLength(2)

    store.open(null)
    expect(store.messages).toEqual([])
    expect(store.changes).toEqual([])
  })

  it('discards the proposal and starts over', async () => {
    vi.mocked(sendNewTripPlannerMessage).mockResolvedValue(reply('好了。', [sensoJi], kyoto))
    const store = usePlannerStore()
    store.open(null)
    await store.send('京都')

    store.discard()
    expect(store.changes).toEqual([])
    expect(store.trip).toBeNull()
    expect(store.messages).toHaveLength(2)

    store.startOver()
    expect(store.messages).toEqual([])
  })
})
