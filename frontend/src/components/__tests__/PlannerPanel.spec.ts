import { afterEach, describe, expect, it } from 'vitest'
import { mount, type VueWrapper } from '@vue/test-utils'
import PlannerPanel from '../PlannerPanel.vue'
import type { PlanChange } from '@/types/planner'

let wrapper: VueWrapper | null = null

const sensoJi: PlanChange = {
  kind: 'Add',
  ref: 'new-1',
  name: 'Senso-ji',
  place: {
    placeId: 'senso-ji',
    name: 'Senso-ji',
    address: 'Asakusa, Tokyo',
    latitude: 35.7,
    longitude: 139.8,
    googleMapsUri: 'https://maps.google.com/?cid=1',
  },
  date: '2026-12-01',
  startTime: '09:30:00',
  endTime: '11:00:00',
  fromDate: null,
  fromStartTime: null,
  category: 'Sightseeing',
  cost: 0,
  currency: 'TWD',
}

const breakfastRemoved: PlanChange = {
  ...sensoJi,
  kind: 'Remove',
  ref: 'breakfast',
  name: 'Breakfast',
  place: null,
  startTime: '08:00:00',
  endTime: '09:00:00',
}

function mountPanel(props: Record<string, unknown> = {}) {
  wrapper = mount(PlannerPanel, {
    props: { open: true, tripStart: '2026-12-01', messages: [], changes: [], ...props },
    attachTo: document.body,
  })
  return wrapper
}

function find(testid: string) {
  return document.querySelector(`[data-testid="${testid}"]`) as HTMLElement | null
}

function findAll(testid: string) {
  return [...document.querySelectorAll(`[data-testid="${testid}"]`)] as HTMLElement[]
}

describe('PlannerPanel', () => {
  afterEach(() => {
    wrapper?.unmount()
    wrapper = null
  })

  it('introduces itself with examples that fill the message', async () => {
    mountPanel()

    expect(find('planner-intro')?.textContent).toContain('nothing changes until you press Apply')
    findAll('planner-example')[0]!.click()
    await wrapper!.vm.$nextTick()

    const input = document.querySelector('textarea') as HTMLTextAreaElement
    expect(input.value).toBe('Fill my empty days with food and museums')
  })

  it('sends the message on Enter and clears the input', async () => {
    const panel = mountPanel()
    const input = panel.find('textarea')

    await input.setValue('  Plan day 1  ')
    await input.trigger('keydown', { key: 'Enter' })

    expect(panel.emitted('send')).toEqual([['Plan day 1']])
    expect((input.element as HTMLTextAreaElement).value).toBe('')
  })

  it('puts the message back when sending fails', async () => {
    const panel = mountPanel()
    const input = panel.find('textarea')

    await input.setValue('Plan day 1')
    await input.trigger('keydown', { key: 'Enter' })
    await panel.setProps({ sending: true })
    await panel.setProps({ sending: false, error: 'You are sending messages too fast.' })

    expect((input.element as HTMLTextAreaElement).value).toBe('Plan day 1')
  })

  it('keeps the input empty after a successful send', async () => {
    const panel = mountPanel()
    const input = panel.find('textarea')

    await input.setValue('Plan day 1')
    await input.trigger('keydown', { key: 'Enter' })
    await panel.setProps({ sending: true })
    await panel.setProps({ sending: false })

    expect((input.element as HTMLTextAreaElement).value).toBe('')
  })

  it('keeps Shift+Enter for a new line', async () => {
    const panel = mountPanel()
    const input = panel.find('textarea')

    await input.setValue('Plan')
    await input.trigger('keydown', { key: 'Enter', shiftKey: true })

    expect(panel.emitted('send')).toBeUndefined()
  })

  it('cannot send while the planner is thinking', async () => {
    const panel = mountPanel({ sending: true })
    await panel.find('textarea').setValue('Plan')

    expect(find('planner-thinking')).not.toBeNull()
    expect((find('planner-send') as HTMLButtonElement).disabled).toBe(true)
  })

  it('shows the conversation', () => {
    mountPanel({
      messages: [
        { role: 'User', text: 'Plan day 1' },
        { role: 'Assistant', text: 'Here you go.' },
      ],
    })

    const messages = findAll('planner-message')
    expect(messages.map((item) => item.textContent?.trim())).toEqual(['Plan day 1', 'Here you go.'])
    expect(messages.map((item) => item.dataset.role)).toEqual(['User', 'Assistant'])
    expect(find('planner-intro')).toBeNull()
  })

  it('previews the proposed changes in time order', () => {
    mountPanel({ changes: [sensoJi, breakfastRemoved] })

    const changes = findAll('planner-change')
    expect(changes).toHaveLength(2)
    expect(changes[0]!.textContent).toContain('Remove Breakfast')
    expect(changes[0]!.classList).toContain('kind-remove')
    expect(changes[1]!.textContent).toContain('Add Senso-ji')
    expect(changes[1]!.textContent).toContain('Day 1 · 09:30–11:00')
    expect(changes[1]!.textContent).toContain('Asakusa, Tokyo')
    expect(find('planner-apply')?.textContent?.trim()).toBe('Apply 2 changes')
  })

  it('applies or discards the proposal', async () => {
    const panel = mountPanel({ changes: [sensoJi] })

    find('planner-apply')!.click()
    find('planner-discard')!.click()

    expect(panel.emitted('apply')).toHaveLength(1)
    expect(panel.emitted('discard')).toHaveLength(1)
  })

  it('disables the actions while applying', () => {
    mountPanel({ changes: [sensoJi], applying: true })

    expect((find('planner-apply') as HTMLButtonElement).disabled).toBe(true)
    expect(find('planner-apply')?.textContent?.trim()).toBe('Applying...')
    expect((find('planner-discard') as HTMLButtonElement).disabled).toBe(true)
  })

  it('shows an error that can be dismissed', async () => {
    const panel = mountPanel({ error: 'The AI planner is unavailable.' })

    expect(find('planner-error')?.textContent).toContain('The AI planner is unavailable.')
    find('dismiss-planner-error')!.click()

    expect(panel.emitted('dismissError')).toHaveLength(1)
  })

  it('starts over only when there is a conversation', async () => {
    const panel = mountPanel()
    expect(find('planner-start-over')).toBeNull()

    await panel.setProps({ messages: [{ role: 'User', text: 'Hi' }] })
    find('planner-start-over')!.click()

    expect(panel.emitted('startOver')).toHaveLength(1)
  })

  it('is a chat window that keeps the page usable', () => {
    mountPanel()

    const panel = find('planner-panel')!
    expect(panel.getAttribute('role')).toBe('dialog')
    expect(panel.getAttribute('aria-modal')).toBe('false')
    expect(document.querySelector('.backdrop')).toBeNull()
  })

  it('closes with Escape', async () => {
    const panel = mountPanel()

    await panel.find('textarea').trigger('keydown', { key: 'Escape' })

    expect(panel.emitted('close')).toHaveLength(1)
  })

  it('closes when the dimmed page behind it is tapped', () => {
    const panel = mountPanel()

    find('planner-backdrop')!.click()

    expect(panel.emitted('close')).toHaveLength(1)
  })

  it('closes when pulled down by its header but not by a small nudge', async () => {
    const panel = mountPanel()
    const header = panel.find('.planner-header')

    await header.trigger('touchstart', { touches: [{ clientY: 100 }] })
    await header.trigger('touchend', { changedTouches: [{ clientY: 130 }] })
    expect(panel.emitted('close')).toBeUndefined()

    await header.trigger('touchstart', { touches: [{ clientY: 100 }] })
    await header.trigger('touchend', { changedTouches: [{ clientY: 200 }] })
    expect(panel.emitted('close')).toHaveLength(1)
  })

  it('is not shown when closed', () => {
    mountPanel({ open: false })

    expect(find('planner-panel')).toBeNull()
  })

  it('helps start a new trip when there is no trip yet', () => {
    mountPanel({ tripStart: null })

    expect(find('planner-intro')?.textContent).toContain('Create trip')
    expect(findAll('planner-example')[0]!.textContent).toContain('Kyoto')
  })

  it('shows the proposed new trip and creates it', async () => {
    const panel = mountPanel({
      tripStart: null,
      proposedTrip: {
        name: '京都之旅',
        destination: null,
        startDate: '2026-12-01',
        endDate: '2026-12-02',
      },
      changes: [sensoJi],
    })

    expect(find('planner-trip')?.textContent).toContain('京都之旅')
    expect(find('planner-trip')?.textContent).toContain('2 days')
    expect(findAll('planner-change')[0]!.textContent).toContain('Day 1')
    expect(find('planner-apply')?.textContent?.trim()).toBe('Create trip')
    find('planner-apply')!.click()

    expect(panel.emitted('apply')).toHaveLength(1)
  })

  it('closes', () => {
    const panel = mountPanel()

    find('close-planner')!.click()

    expect(panel.emitted('close')).toHaveLength(1)
  })
})
