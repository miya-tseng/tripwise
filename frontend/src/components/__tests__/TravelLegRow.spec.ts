import { describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'
import TravelLegRow from '../TravelLegRow.vue'
import type { TravelLeg } from '@/types/travel'

const leg: TravelLeg = {
  fromActivityId: 'temple',
  toActivityId: 'tower',
  date: '2026-12-01',
  mode: 'Transit',
  modeChosen: false,
  found: true,
  distanceMeters: 1783,
  durationMinutes: 12,
  transfers: 0,
  gapMinutes: 30,
  notEnoughTime: false,
}

function mountRow(props: Partial<InstanceType<typeof TravelLegRow>['$props']> = {}) {
  return mount(TravelLegRow, {
    props: {
      leg,
      toName: 'Tokyo Skytree',
      fromName: 'Senso-ji',
      directionsUrl: 'https://maps.example/dir',
      ...props,
    },
  })
}

describe('TravelLegRow', () => {
  it('shows how long it takes and how far it is', () => {
    const wrapper = mountRow()

    expect(wrapper.get('[data-testid="travel-summary"]').text()).toBe('12 min · 1.8 km')
    expect(wrapper.find('[data-testid="travel-warning"]').exists()).toBe(false)
    expect(wrapper.get('[data-testid="directions-link"]').attributes('href')).toBe(
      'https://maps.example/dir',
    )
  })

  it('warns when there is not enough time to get there', () => {
    const wrapper = mountRow({ leg: { ...leg, gapMinutes: 5, notEnoughTime: true } })

    const warning = wrapper.get('[data-testid="travel-warning"]')
    expect(warning.text()).toContain('Not enough time to get there')
    expect(warning.attributes('title')).toBe('Only 5 min between activities')
  })

  it('says when no route was found', () => {
    const wrapper = mountRow({ leg: { ...leg, found: false } })

    expect(wrapper.get('[data-testid="travel-summary"]').text()).toBe('No route found')
  })

  it('lets the traveller choose how to get there', async () => {
    const wrapper = mountRow()
    const mode = wrapper.get('[data-testid="travel-mode"]')
    const trigger = mode.get('[data-testid="select-trigger"]')

    expect(trigger.text()).toContain('Transit')
    expect(trigger.attributes('aria-label')).toBe('How to get to Tokyo Skytree')
    await trigger.trigger('click')
    const walk = mode
      .findAll('[data-testid="select-option"]')
      .find((option) => option.text().includes('Walk'))
    await walk!.trigger('click')

    expect(wrapper.emitted('mode')).toEqual([['Walk']])
  })

  it('only shows the directions link while the leg is loading', () => {
    const wrapper = mountRow({ leg: null })

    expect(wrapper.find('[data-testid="travel-mode"]').exists()).toBe(false)
    expect(wrapper.find('[data-testid="directions-link"]').exists()).toBe(true)
  })
})
