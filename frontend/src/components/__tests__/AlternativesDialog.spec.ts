import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { DOMWrapper, flushPromises, mount, type VueWrapper } from '@vue/test-utils'
import { createPinia, setActivePinia } from 'pinia'
import { fetchAlternativeCenter, fetchAlternatives, replaceActivityPlace } from '@/api/alternatives'
import { searchPlaces } from '@/api/places'
import { i18n } from '@/i18n'
import { useScheduleStore } from '@/stores/schedule'
import type { Activity } from '@/types/activity'
import type { Alternative } from '@/types/alternative'
import type { Place } from '@/types/place'
import ActivityItem from '../ActivityItem.vue'

vi.mock('@/api/alternatives')
vi.mock('@/api/places')

function place(placeId: string, name: string): Place {
  return {
    placeId,
    name,
    address: `${name} address`,
    latitude: 35.71,
    longitude: 139.79,
    googleMapsUri: `https://maps.google.com/?cid=${placeId}`,
  }
}

const lunch: Activity = {
  id: 'lunch-id',
  name: 'Daikokuya Tempura',
  date: '2026-12-01',
  startTime: '12:00:00',
  endTime: '13:00:00',
  cost: 0,
  currency: 'TWD',
  costInTwd: 0,
  category: 'Food',
  bookingStatus: 'NotNeeded',
  notes: 'Counter seats',
  confirmationCode: '',
  link: null,
  place: place('daikokuya', 'Daikokuya Tempura'),
}

const yoroiya: Alternative = {
  place: place('yoroiya', 'Asakusa Yoroiya Ramen'),
  distanceMeters: 270,
  rating: 4.1,
  ratingCount: 1800,
  openAtActivityTime: true,
}

const izakaya: Alternative = {
  place: place('izakaya', 'Asakusa Hoppy Street Izakaya'),
  distanceMeters: 1340,
  rating: null,
  ratingCount: null,
  openAtActivityTime: false,
}

let wrapper: VueWrapper | null = null

function body(): DOMWrapper<Element> {
  return new DOMWrapper(document.body)
}

function dialog(): DOMWrapper<Element> {
  return body().find('[data-testid="alternatives-dialog"]')
}

function mountItem(activity: Activity = lunch) {
  const store = useScheduleStore()
  store.trip = {
    id: 'tokyo-id',
    name: 'Tokyo',
    startDate: '2026-12-01',
    endDate: '2026-12-02',
    days: 2,
  }
  store.days = [
    { date: '2026-12-01', activities: [activity] },
    { date: '2026-12-02', activities: [] },
  ]
  wrapper = mount(ActivityItem, { props: { activity }, attachTo: document.body })
  return { store, item: wrapper }
}

async function openFor(reason: 'closed' | 'raining' | 'other') {
  await wrapper!.find('[data-testid="find-alternative"]').trigger('click')
  await body().find(`[data-testid="alternative-reason-${reason}"]`).trigger('click')
  await flushPromises()
}

describe('Finding an alternative', () => {
  beforeEach(() => {
    vi.resetAllMocks()
    setActivePinia(createPinia())
  })

  afterEach(() => {
    wrapper?.unmount()
    wrapper = null
    i18n.global.locale.value = 'en'
  })

  it('is offered for places and for sights or meals without a place', () => {
    mountItem({ ...lunch, place: null })

    expect(wrapper!.find('[data-testid="find-alternative"]').exists()).toBe(true)
  })

  it('is not offered for activities that are not places', () => {
    mountItem({ ...lunch, place: null, category: 'Other' })

    expect(wrapper!.find('[data-testid="find-alternative"]').exists()).toBe(false)
  })

  it('asks what happened before searching', async () => {
    mountItem()

    await wrapper!.find('[data-testid="find-alternative"]').trigger('click')

    expect(dialog().text()).toContain('Instead of Daikokuya Tempura')
    expect(dialog().text()).toContain('What happened?')
    const reasons = dialog()
      .findAll('[data-testid^="alternative-reason-"]')
      .map((item) => item.text())
    expect(reasons).toEqual(["It's closed", "It's raining", 'Something else'])
    expect(fetchAlternatives).not.toHaveBeenCalled()
  })

  it('shows nearby alternatives for the chosen reason in two clicks', async () => {
    vi.mocked(fetchAlternatives).mockResolvedValue([yoroiya, izakaya])
    mountItem()

    await openFor('raining')

    expect(fetchAlternatives).toHaveBeenCalledWith('tokyo-id', 'lunch-id', 'Raining')
    const items = dialog().findAll('[data-testid="alternative"]')
    expect(items).toHaveLength(2)
    expect(items[0]!.find('[data-testid="alternative-name"]').text()).toBe('Asakusa Yoroiya Ramen')
    expect(items[0]!.find('[data-testid="alternative-distance"]').text()).toBe('270 m')
    expect(items[0]!.find('[data-testid="alternative-rating"]').text()).toBe('★ 4.1 (1,800)')
    expect(items[0]!.find('[data-testid="alternative-hours"]').text()).toBe('Open at 12:00')
    expect(items[1]!.find('[data-testid="alternative-distance"]').text()).toBe('1.3 km')
    expect(items[1]!.find('[data-testid="alternative-rating"]').exists()).toBe(false)
    expect(items[1]!.find('[data-testid="alternative-hours"]').text()).toBe(
      'May be closed at 12:00',
    )
    expect(dialog().find('[aria-pressed="true"]').text()).toBe("It's raining")
  })

  it('links every alternative to Google Maps', async () => {
    vi.mocked(fetchAlternatives).mockResolvedValue([yoroiya])
    mountItem()

    await openFor('closed')

    const link = dialog().find('[data-testid="alternative-map-link"]')
    expect(link.attributes('href')).toContain('query_place_id=yoroiya')
    expect(link.attributes('target')).toBe('_blank')
  })

  it('searches again when another reason is chosen', async () => {
    vi.mocked(fetchAlternatives).mockResolvedValueOnce([yoroiya]).mockResolvedValueOnce([])
    mountItem()

    await openFor('closed')
    await dialog().find('[data-testid="alternative-reason-other"]').trigger('click')
    await flushPromises()

    expect(fetchAlternatives).toHaveBeenLastCalledWith('tokyo-id', 'lunch-id', 'Other')
    expect(dialog().find('[data-testid="alternatives-empty"]').text()).toBe(
      'No suitable places nearby.',
    )
  })

  it('shows an error when alternatives cannot be found', async () => {
    vi.mocked(fetchAlternatives).mockRejectedValue(new Error('Bad gateway'))
    mountItem()

    await openFor('closed')

    expect(dialog().find('[data-testid="alternatives-error"]').text()).toBe(
      "Couldn't find alternatives right now. Please try again.",
    )
  })

  it('lets the traveller search for a place of their own instead', async () => {
    vi.useFakeTimers()
    vi.mocked(searchPlaces).mockResolvedValue([
      { placeId: 'lin-heung', name: 'Lin Heung Kui', description: 'Central, Hong Kong' },
    ])
    const replaced: Activity = { ...lunch, name: 'Lin Heung Kui' }
    vi.mocked(replaceActivityPlace).mockResolvedValue(replaced)
    mountItem()

    await wrapper!.find('[data-testid="find-alternative"]').trigger('click')
    const section = dialog().find('[data-testid="alternative-search"]')
    expect(section.text()).toContain('Or search for a place yourself')
    await section.find('[data-testid="place-search-input"]').setValue('lin heung')
    await vi.advanceTimersByTimeAsync(300)
    await flushPromises()
    await dialog().find('[data-testid="place-option"]').trigger('click')
    await flushPromises()
    vi.useRealTimers()

    expect(searchPlaces).toHaveBeenCalledWith(
      'lin heung',
      expect.any(String),
      { latitude: 35.71, longitude: 139.79 },
      'any',
    )
    document.querySelector<HTMLButtonElement>('[data-testid="choose-searched-place"]')!.click()
    await flushPromises()

    expect(replaceActivityPlace).toHaveBeenCalledWith('tokyo-id', 'lunch-id', 'lin-heung')
    expect(dialog().exists()).toBe(false)
  })

  it('searches near where an activity without a place is', async () => {
    vi.useFakeTimers()
    vi.mocked(fetchAlternativeCenter).mockResolvedValue({ latitude: 22.28, longitude: 114.15 })
    vi.mocked(searchPlaces).mockResolvedValue([])
    mountItem({ ...lunch, name: '午餐：添好運', place: null })

    await wrapper!.find('[data-testid="find-alternative"]').trigger('click')
    await flushPromises()
    await dialog().find('[data-testid="place-search-input"]').setValue('點心')
    await vi.advanceTimersByTimeAsync(300)
    await flushPromises()
    vi.useRealTimers()

    expect(fetchAlternativeCenter).toHaveBeenCalledWith('tokyo-id', 'lunch-id')
    expect(searchPlaces).toHaveBeenCalledWith(
      '點心',
      expect.any(String),
      { latitude: 22.28, longitude: 114.15 },
      'any',
    )
  })

  it('replaces the place of the activity when one is chosen', async () => {
    vi.mocked(fetchAlternatives).mockResolvedValue([yoroiya])
    const replaced: Activity = { ...lunch, name: 'Asakusa Yoroiya Ramen', place: yoroiya.place }
    vi.mocked(replaceActivityPlace).mockResolvedValue(replaced)
    const { store } = mountItem()

    await openFor('closed')
    await dialog().find('[data-testid="choose-alternative"]').trigger('click')
    await flushPromises()

    expect(replaceActivityPlace).toHaveBeenCalledWith('tokyo-id', 'lunch-id', 'yoroiya')
    expect(store.days[0]!.activities).toEqual([replaced])
    expect(dialog().exists()).toBe(false)
  })

  it('keeps the dialog open with an error when the place cannot be replaced', async () => {
    vi.mocked(fetchAlternatives).mockResolvedValue([yoroiya])
    vi.mocked(replaceActivityPlace).mockRejectedValue(new Error('Place not found.'))
    const { store } = mountItem()

    await openFor('closed')
    await dialog().find('[data-testid="choose-alternative"]').trigger('click')
    await flushPromises()

    expect(dialog().find('[data-testid="alternatives-error"]').text()).toBe(
      "Couldn't switch the place. Please try again.",
    )
    expect(store.days[0]!.activities).toEqual([lunch])
  })

  it('changes nothing when cancelled', async () => {
    vi.mocked(fetchAlternatives).mockResolvedValue([yoroiya])
    const { store } = mountItem()

    await openFor('closed')
    await dialog().find('[data-testid="cancel-alternatives"]').trigger('click')

    expect(dialog().exists()).toBe(false)
    expect(replaceActivityPlace).not.toHaveBeenCalled()
    expect(store.days[0]!.activities).toEqual([lunch])
  })

  it('does not open the activity editor when the dialog is used', async () => {
    vi.mocked(fetchAlternatives).mockResolvedValue([])
    mountItem()

    await wrapper!.find('[data-testid="find-alternative"]').trigger('click')
    await dialog().find('[data-testid="alternative-reason-closed"]').trigger('click')
    await flushPromises()
    await dialog().trigger('click')

    expect(wrapper!.emitted('edit')).toBeUndefined()
  })

  it('speaks Traditional Chinese', async () => {
    i18n.global.locale.value = 'zh-TW'
    vi.mocked(fetchAlternatives).mockResolvedValue([yoroiya])
    mountItem()

    expect(wrapper!.find('[data-testid="find-alternative"]').attributes('aria-label')).toBe(
      '把「Daikokuya Tempura」換掉',
    )
    await openFor('closed')

    const reasons = dialog()
      .findAll('[data-testid^="alternative-reason-"]')
      .map((item) => item.text())
    expect(reasons).toEqual(['店家沒開', '下雨', '換點別的'])
    expect(dialog().find('[data-testid="alternative-hours"]').text()).toBe('12:00 有營業')
    expect(dialog().find('[data-testid="alternative-rating"]').text()).toBe('★ 4.1（1,800 則評論）')
    expect(dialog().find('[data-testid="choose-alternative"]').text()).toBe('換成這裡')
  })
})
