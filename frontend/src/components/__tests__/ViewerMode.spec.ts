import { afterEach, describe, expect, it, vi } from 'vitest'
import type { Component } from 'vue'
import { mount, RouterLinkStub, type VueWrapper } from '@vue/test-utils'
import { createPinia } from 'pinia'
import type { Activity, ScheduleDay } from '@/types/activity'
import type { ChecklistItem } from '@/types/checklist'
import type { TripRole } from '@/types/sharing'
import type { Stay } from '@/types/stay'
import type { TravelLeg } from '@/types/travel'
import { SECTIONS } from '@/utils/checklist'
import { provideAccess } from '@/test/tripAccess'
import BoardView from '../BoardView.vue'
import ChecklistSectionCard from '../ChecklistSectionCard.vue'
import DayStayRow from '../DayStayRow.vue'
import PlannerPanel from '../PlannerPanel.vue'
import ScheduleDays from '../ScheduleDays.vue'
import StaysSummary from '../StaysSummary.vue'
import TableView from '../TableView.vue'
import TravelLegRow from '../TravelLegRow.vue'
import TripPageHeader from '../TripPageHeader.vue'
import TripScheduleHeader from '../TripScheduleHeader.vue'

vi.mock('@/utils/googleMaps', async (importOriginal) => ({
  ...(await importOriginal<typeof import('@/utils/googleMaps')>()),
  hasMapsKey: vi.fn<() => boolean>(() => false),
}))

const place = (name: string, latitude: number, longitude: number) => ({
  placeId: `${name}-id`,
  name,
  address: `${name} address`,
  latitude,
  longitude,
  googleMapsUri: 'https://maps.google.com/?cid=1',
})

function activity(id: string, startTime: string, endTime: string, withPlace = true): Activity {
  return {
    id,
    name: id,
    date: '2026-12-01',
    startTime,
    endTime,
    cost: 0,
    currency: 'TWD',
    costInTwd: 0,
    category: 'Sightseeing',
    bookingStatus: 'NotNeeded',
    notes: '',
    confirmationCode: '',
    link: null,
    place: withPlace ? place(id, 35.7, 139.8) : null,
  }
}

const temple = activity('Senso-ji', '09:00:00', '10:00:00')
const tower = activity('Skytree', '11:00:00', '12:00:00')

const hotel: Stay = {
  id: 'stay-1',
  name: 'Hotel Gracery',
  checkIn: '2026-12-01',
  checkOut: '2026-12-03',
  nights: 2,
  cost: 0,
  currency: 'TWD',
  costInTwd: 0,
  bookingStatus: 'NotNeeded',
  confirmationCode: '',
  place: null,
}

const days: ScheduleDay[] = [
  { date: '2026-12-01', activities: [temple, tower], stay: hotel },
  { date: '2026-12-02', activities: [] },
]

const leg: TravelLeg = {
  fromActivityId: 'Senso-ji',
  toActivityId: 'Skytree',
  date: '2026-12-01',
  mode: 'Walk',
  modeChosen: true,
  found: true,
  distanceMeters: 1500,
  durationMinutes: 20,
  transfers: 0,
  gapMinutes: 60,
  notEnoughTime: false,
}

const wrappers: VueWrapper[] = []

function mountAs(role: TripRole | null, component: Component, props: Record<string, unknown>) {
  const wrapper: VueWrapper = mount(component, {
    props,
    attachTo: document.body,
    global: {
      plugins: [createPinia()],
      provide: provideAccess(role),
      stubs: { RouterLink: RouterLinkStub },
    },
  })
  wrappers.push(wrapper)
  return wrapper
}

function has(wrapper: VueWrapper, testid: string): boolean {
  return wrapper.find(`[data-testid="${testid}"]`).exists()
}

afterEach(() => {
  wrappers.splice(0).forEach((wrapper) => wrapper.unmount())
})

describe('viewer mode', () => {
  describe('trip header', () => {
    const headerProps = {
      trip: {
        id: 'trip-1',
        name: 'Tokyo',
        startDate: '2026-12-01',
        endDate: '2026-12-02',
        days: 2,
      },
      activityCount: 2,
      budget: 'NT$0',
      ratesNote: '',
      scheduleView: 'timeline',
      dates: ['2026-12-01', '2026-12-02'],
      activeDayIndex: 0,
      today: '2026-11-01',
      bookingOptions: [],
      booking: 'all',
      categories: [],
      category: null,
    }

    it('hides editing and shows a view-only badge to a viewer', () => {
      const header = mountAs('Viewer', TripScheduleHeader, headerProps)

      expect(has(header, 'edit-trip')).toBe(false)
      expect(has(header, 'add-activity')).toBe(false)
      expect(header.find('[data-testid="view-only-badge"]').text()).toBe('View only')
      expect(header.find('[data-testid="share-trip"]').text()).toBe('Members')
    })

    it('lets an editor edit and see the members', () => {
      const header = mountAs('Editor', TripScheduleHeader, headerProps)

      expect(has(header, 'edit-trip')).toBe(true)
      expect(has(header, 'add-activity')).toBe(true)
      expect(has(header, 'view-only-badge')).toBe(false)
      expect(header.find('[data-testid="share-trip"]').text()).toBe('Members')
    })

    it('offers sharing to the owner', () => {
      const header = mountAs('Owner', TripScheduleHeader, headerProps)

      expect(header.find('[data-testid="share-trip"]').text()).toBe('Share')
    })

    it('shows no share button before the role is known', () => {
      const header = mountAs(null, TripScheduleHeader, headerProps)

      expect(has(header, 'share-trip')).toBe(false)
      expect(has(header, 'add-activity')).toBe(true)
    })

    it('shows the badge on the overview and checklist header too', () => {
      const header = mountAs('Viewer', TripPageHeader, { name: 'Tokyo' })

      expect(has(header, 'view-only-badge')).toBe(true)
      expect(has(header, 'share-trip')).toBe(true)
    })
  })

  describe('timeline', () => {
    it('hides adding, editing, deleting and replacing for a viewer', async () => {
      const timeline = mountAs('Viewer', ScheduleDays, { days })

      for (const testid of [
        'add-to-day',
        'edit-activity',
        'delete-activity',
        'suggest-activity',
        'find-alternative',
        'best-route',
      ]) {
        expect({ testid, shown: has(timeline, testid) }).toEqual({ testid, shown: false })
      }
      expect(timeline.find('[data-testid="day-empty"]').element.tagName).toBe('P')

      await timeline.find('[data-testid="activity-item"]').trigger('click')
      expect(timeline.emitted('edit')).toBeUndefined()
    })

    it('keeps every action for an editor', async () => {
      const timeline = mountAs('Editor', ScheduleDays, { days })

      for (const testid of ['add-to-day', 'edit-activity', 'delete-activity', 'best-route']) {
        expect({ testid, shown: has(timeline, testid) }).toEqual({ testid, shown: true })
      }

      await timeline.find('[data-testid="activity-item"]').trigger('click')
      expect(timeline.emitted('edit')).toHaveLength(1)
    })

    it('shows the travel mode as text to a viewer', () => {
      const row = mountAs('Viewer', TravelLegRow, {
        leg,
        toName: 'Skytree',
        fromName: 'Senso-ji',
        directionsUrl: 'https://maps.example/dir',
      })

      expect(has(row, 'travel-mode')).toBe(false)
      expect(row.find('[data-testid="travel-fixed-mode"]').text()).toContain('Walk')
    })

    it('does not open stays for a viewer', async () => {
      const tonight = mountAs('Viewer', DayStayRow, { day: days[0], kind: 'tonight' })
      await tonight.find('[data-testid="day-stay"]').trigger('click')
      expect(tonight.find('[data-testid="day-stay"]').element.tagName).toBe('DIV')
      expect(tonight.emitted('editStay')).toBeUndefined()

      const missing = mountAs('Viewer', DayStayRow, { day: days[1], kind: 'tonight' })
      expect(has(missing, 'day-add-stay')).toBe(false)
      expect(missing.find('[data-testid="day-no-stay"]').text()).toContain('No stay')
    })

    it('hides adding a stay and opening a stay card for a viewer', async () => {
      const summary = mountAs('Viewer', StaysSummary, { stays: [hotel], nightsWithoutStay: 1 })

      expect(has(summary, 'add-stay')).toBe(false)
      await summary.find('[data-testid="stay-card"]').trigger('click')
      expect(summary.emitted('edit')).toBeUndefined()
    })
  })

  describe('board and table', () => {
    it('does not let a viewer drag, move or add on the board', async () => {
      const board = mountAs('Viewer', BoardView, { days })

      expect(has(board, 'board-add')).toBe(false)
      expect(has(board, 'move-menu')).toBe(false)
      expect(board.find('[data-testid="board-card"]').attributes('draggable')).toBe('false')
      expect(board.find('[data-testid="board-card-name"]').element.tagName).toBe('SPAN')
    })

    it('keeps the board editable for an editor', () => {
      const board = mountAs('Editor', BoardView, { days })

      expect(has(board, 'board-add')).toBe(true)
      expect(board.find('[data-testid="board-card"]').attributes('draggable')).toBe('true')
    })

    it('does not open the editor from the table for a viewer', async () => {
      const table = mountAs('Viewer', TableView, { days })

      await table.find('[data-testid="table-row"]').trigger('click')

      expect(table.emitted('edit')).toBeUndefined()
    })
  })

  describe('checklist', () => {
    const toPack = SECTIONS[1]!
    const passport: ChecklistItem = {
      id: 'a',
      text: 'Passport',
      section: 'ToPack',
      done: false,
      dueDate: null,
      position: 0,
    }

    it('shows the list without editing to a viewer', async () => {
      const card = mountAs('Viewer', ChecklistSectionCard, {
        section: toPack,
        items: [passport],
        today: '2026-11-26',
        suggestions: ['Charger'],
      })

      expect(has(card, 'quick-add')).toBe(false)
      expect(has(card, 'suggestions')).toBe(false)
      expect(has(card, 'drag-handle')).toBe(false)
      expect(card.find('[data-testid="item-checkbox"]').attributes('disabled')).toBeDefined()
      expect(card.find('[data-testid="checklist-item"]').attributes('draggable')).toBe('false')

      await card.find('[data-testid="edit-item"]').trigger('click')
      expect(has(card, 'edit-item-form')).toBe(false)
    })
  })

  describe('AI planner', () => {
    it('lets a viewer chat but not apply the changes', () => {
      mountAs('Viewer', PlannerPanel, {
        open: true,
        tripStart: '2026-12-01',
        messages: [{ role: 'User', text: 'Add lunch' }],
        changes: [
          {
            kind: 'Add',
            ref: 'lunch',
            name: 'Lunch',
            place: null,
            date: '2026-12-01',
            startTime: '12:00',
            endTime: '13:00',
            fromDate: null,
            fromStartTime: null,
            category: 'Food',
            cost: 0,
            currency: 'TWD',
          },
        ],
      })

      expect(document.querySelector('[data-testid="planner-apply"]')).toBeNull()
      expect(document.querySelector('[data-testid="planner-view-only"]')).not.toBeNull()
      expect(document.querySelector('[data-testid="planner-send"]')).not.toBeNull()
    })
  })
})
