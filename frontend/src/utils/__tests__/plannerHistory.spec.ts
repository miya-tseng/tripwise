import { describe, expect, it } from 'vitest'
import { recentHistory } from '../plannerHistory'
import type { PlannerMessage } from '@/types/planner'

const user = (text: string): PlannerMessage => ({ role: 'User', text })
const assistant = (text: string): PlannerMessage => ({ role: 'Assistant', text })

describe('recentHistory', () => {
  it('starts the recent history with a user message', () => {
    const messages = [user('1'), assistant('2'), user('3'), assistant('4')]

    expect(recentHistory(messages, 3)).toEqual([user('3'), assistant('4')])
    expect(recentHistory(messages, 10)).toEqual(messages)
    expect(recentHistory([assistant('only')], 10)).toEqual([])
  })
})
