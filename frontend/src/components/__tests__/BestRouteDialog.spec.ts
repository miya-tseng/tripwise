import { afterEach, describe, expect, it } from 'vitest'
import { mount, type VueWrapper } from '@vue/test-utils'
import BestRouteDialog from '../BestRouteDialog.vue'
import type { BestRoute } from '@/types/travel'

let wrapper: VueWrapper | null = null

const shorter: BestRoute = {
  date: '2026-12-01',
  outcome: 'Shorter',
  currentTravelMinutes: 75,
  proposedTravelMinutes: 40,
  savedMinutes: 35,
  activities: [
    {
      activityId: 'a',
      name: 'Senso-ji',
      startTime: '09:00:00',
      endTime: '10:00:00',
      fixed: false,
      moved: false,
    },
    {
      activityId: 'b',
      name: 'Tokyo Skytree',
      startTime: '10:15:00',
      endTime: '11:15:00',
      fixed: false,
      moved: true,
    },
    {
      activityId: 'c',
      name: 'Show',
      startTime: '12:00:00',
      endTime: '13:00:00',
      fixed: true,
      moved: false,
    },
  ],
}

function find(testid: string) {
  return document.querySelector(`[data-testid="${testid}"]`) as HTMLElement | null
}

function mountDialog(props: Record<string, unknown> = {}) {
  wrapper = mount(BestRouteDialog, {
    props: { open: true, dayNumber: 2, route: shorter, ...props },
    attachTo: document.body,
  })
  return wrapper
}

describe('BestRouteDialog', () => {
  afterEach(() => {
    wrapper?.unmount()
    wrapper = null
  })

  it('shows the time saved and the new order', () => {
    mountDialog()

    expect(document.body.textContent).toContain('Best route for day 2')
    expect(find('best-route-saving')?.textContent?.trim()).toBe('Saves 35 min of travel')
    expect(document.body.textContent).toContain('Travel 1 h 15 min → 40 min')
    const stops = [...document.querySelectorAll('[data-testid="best-route-stop"]')]
    expect(
      stops.map((stop) => [...stop.children].map((cell) => cell.textContent?.trim()).join(' | ')),
    ).toEqual([
      '09:00 – 10:00 | Senso-ji',
      '10:15 – 11:15 | Tokyo Skytree | New time',
      '12:00 – 13:00 | Show | 🔒',
    ])
  })

  it('applies or closes', async () => {
    const dialog = mountDialog()

    find('best-route-apply')!.click()
    find('best-route-close')!.click()
    await dialog.vm.$nextTick()

    expect(dialog.emitted('apply')).toHaveLength(1)
    expect(dialog.emitted('close')).toHaveLength(1)
  })

  it.each([
    ['AlreadyBest', 'This day is already in the best order.'],
    ['DoesNotFit', 'A better order would run past midnight, so the day stays as it is.'],
  ] as const)('explains a %s result without offering to apply', (outcome, text) => {
    mountDialog({ route: { ...shorter, outcome } })

    expect(find('best-route-notice')?.textContent?.trim()).toBe(text)
    expect(find('best-route-apply')).toBeNull()
  })

  it('shows that it is still looking', () => {
    mountDialog({ route: null, loading: true })

    expect(find('best-route-loading')?.textContent?.trim()).toBe('Finding the shortest order…')
  })

  it('shows an error', () => {
    mountDialog({ error: 'Activity overlap' })

    expect(find('best-route-error')?.textContent).toBe('Activity overlap')
  })
})
