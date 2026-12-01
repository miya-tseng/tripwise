import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createMemoryStorage } from '@/test/memoryStorage'
import { recentHistory, saveConversation, savedConversation } from '../plannerHistory'
import type { PlannerMessage } from '@/types/planner'

const user = (text: string): PlannerMessage => ({ role: 'User', text })
const assistant = (text: string): PlannerMessage => ({ role: 'Assistant', text })

describe('planner history', () => {
  beforeEach(() => {
    vi.stubGlobal('localStorage', createMemoryStorage())
  })

  it('saves and reads a conversation per scope', () => {
    saveConversation('tokyo', [user('Hi'), assistant('Hello')])

    expect(savedConversation('tokyo')).toEqual([user('Hi'), assistant('Hello')])
    expect(savedConversation('kyoto')).toEqual([])
  })

  it('removes an empty conversation', () => {
    saveConversation('tokyo', [user('Hi')])
    saveConversation('tokyo', [])

    expect(localStorage.getItem('tripwise.planner.tokyo')).toBeNull()
  })

  it('keeps only the latest 60 messages', () => {
    const messages = Array.from({ length: 70 }, (_, index) => user(`m${index}`))

    saveConversation('tokyo', messages)

    expect(savedConversation('tokyo')).toHaveLength(60)
    expect(savedConversation('tokyo')[0]).toEqual(user('m10'))
  })

  it('ignores broken saved data', () => {
    localStorage.setItem('tripwise.planner.tokyo', '{not json')
    localStorage.setItem('tripwise.planner.kyoto', JSON.stringify([{ role: 'Bot' }, user('ok')]))

    expect(savedConversation('tokyo')).toEqual([])
    expect(savedConversation('kyoto')).toEqual([user('ok')])
  })

  it('works when storage is blocked', () => {
    vi.stubGlobal('localStorage', {
      getItem: () => {
        throw new Error('blocked')
      },
      setItem: () => {
        throw new Error('blocked')
      },
      removeItem: () => {
        throw new Error('blocked')
      },
    })

    expect(() => saveConversation('tokyo', [user('Hi')])).not.toThrow()
    expect(savedConversation('tokyo')).toEqual([])
  })

  it('starts the recent history with a user message', () => {
    const messages = [user('1'), assistant('2'), user('3'), assistant('4')]

    expect(recentHistory(messages, 3)).toEqual([user('3'), assistant('4')])
    expect(recentHistory(messages, 10)).toEqual(messages)
    expect(recentHistory([assistant('only')], 10)).toEqual([])
  })
})
