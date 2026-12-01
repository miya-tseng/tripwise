import { describe, expect, it } from 'vitest'
import {
  formatDistance,
  formatDuration,
  legsByDestination,
  legSummary,
  returnLegsByDate,
} from '../travel'
import type { TravelLeg } from '@/types/travel'

const leg: TravelLeg = {
  fromActivityId: 'a',
  toActivityId: 'b',
  date: '2026-12-01',
  mode: 'Transit',
  modeChosen: false,
  found: true,
  distanceMeters: 7248,
  durationMinutes: 27,
  transfers: 1,
  gapMinutes: 30,
  notEnoughTime: false,
}

describe('travel formatting', () => {
  it('shows minutes, hours, and both', () => {
    expect(formatDuration(12)).toBe('12 min')
    expect(formatDuration(60)).toBe('1 h')
    expect(formatDuration(95)).toBe('1 h 35 min')
  })

  it('shows meters under a kilometer and kilometers above', () => {
    expect(formatDistance(894)).toBe('890 m')
    expect(formatDistance(7248)).toBe('7.2 km')
  })

  it('sums up a transit leg with its transfers', () => {
    expect(legSummary(leg)).toBe('27 min · 7.2 km · 1 transfer')
    expect(legSummary({ ...leg, transfers: 2 })).toBe('27 min · 7.2 km · 2 transfers')
  })

  it('leaves out transfers when walking or without any', () => {
    expect(legSummary({ ...leg, mode: 'Walk' })).toBe('27 min · 7.2 km')
    expect(legSummary({ ...leg, transfers: 0 })).toBe('27 min · 7.2 km')
  })

  it('finds each leg by the activity it leads to', () => {
    expect(legsByDestination([leg])).toEqual({ b: leg })
  })

  it('keeps the way back to the hotel apart, by day', () => {
    const back = { ...leg, fromActivityId: 'b', toActivityId: null, toStayId: 'hotel' }

    expect(legsByDestination([leg, back])).toEqual({ b: leg })
    expect(returnLegsByDate([leg, back])).toEqual({ '2026-12-01': back })
  })
})
