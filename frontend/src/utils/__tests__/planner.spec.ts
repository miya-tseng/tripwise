import { describe, expect, it } from 'vitest'
import type { PlanChange } from '@/types/planner'
import { changesLabel, planChangeView, planTripSummary, sortedChanges } from '../planner'

function change(overrides: Partial<PlanChange>): PlanChange {
  return {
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
    ...overrides,
  }
}

describe('planChangeView', () => {
  it('describes a new activity with its day, time and cost', () => {
    expect(
      planChangeView(change({ date: '2026-12-02', cost: 500, currency: 'JPY' }), '2026-12-01'),
    ).toEqual({
      icon: '+',
      verb: 'Add',
      title: 'Senso-ji',
      detail: 'Day 2 · 09:30–11:00 · ¥500',
    })
  })

  it('leaves out the cost when the activity is free', () => {
    expect(planChangeView(change({}), '2026-12-01').detail).toBe('Day 1 · 09:30–11:00')
  })

  it('describes a move from the old time to the new one', () => {
    const moved = change({
      kind: 'Move',
      ref: 'abc',
      name: 'Breakfast',
      date: '2026-12-02',
      startTime: '08:30:00',
      endTime: '09:30:00',
      fromDate: '2026-12-01',
      fromStartTime: '08:00:00',
    })

    expect(planChangeView(moved, '2026-12-01')).toEqual({
      icon: '↔',
      verb: 'Move',
      title: 'Breakfast',
      detail: 'Day 1 · 08:00 → Day 2 · 08:30–09:30',
    })
  })

  it('describes a removal with the time it had', () => {
    expect(planChangeView(change({ kind: 'Remove', name: 'Breakfast' }), '2026-12-01')).toEqual({
      icon: '−',
      verb: 'Remove',
      title: 'Breakfast',
      detail: 'Day 1 · 09:30–11:00',
    })
  })
})

describe('sortedChanges', () => {
  it('orders changes by day and time without changing the input', () => {
    const late = change({ ref: 'new-1', date: '2026-12-02' })
    const early = change({ ref: 'new-2', startTime: '08:00:00' })
    const changes = [late, early]

    expect(sortedChanges(changes).map((item) => item.ref)).toEqual(['new-2', 'new-1'])
    expect(changes[0]).toBe(late)
  })
})

describe('changesLabel', () => {
  it('counts changes', () => {
    expect(changesLabel(1)).toBe('1 change')
    expect(changesLabel(3)).toBe('3 changes')
  })
})

describe('planTripSummary', () => {
  it('shows the destination, the dates and the length', () => {
    expect(
      planTripSummary({
        name: 'Kyoto',
        destination: {
          placeId: 'kyoto',
          name: 'Kyoto',
          address: 'Japan',
          latitude: 35,
          longitude: 135,
          googleMapsUri: 'https://maps.google.com/?cid=1',
        },
        startDate: '2026-12-10',
        endDate: '2026-12-12',
      }),
    ).toMatch(/^Kyoto · .+ · 3 days$/)
  })
})
