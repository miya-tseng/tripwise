import { beforeEach, describe, expect, it, vi } from 'vitest'
import { defineComponent, h, ref } from 'vue'
import { flushPromises, mount } from '@vue/test-utils'
import { ApiError } from '@/api/http'
import { fetchTripAccess } from '@/api/sharing'
import { provideTripAccess, useTripAccess, type TripAccess } from '../useTripAccess'

vi.mock('@/api/sharing')

function mountWith(tripId: string | null) {
  const id = ref<string | null>(tripId)
  let seen: TripAccess | null = null

  const Child = defineComponent({
    setup() {
      seen = useTripAccess()
      return () => h('span')
    },
  })
  const Parent = defineComponent({
    setup() {
      provideTripAccess(id)
      return () => h(Child)
    },
  })

  const wrapper = mount(Parent)
  return { wrapper, id, access: () => seen! }
}

describe('useTripAccess', () => {
  beforeEach(() => {
    vi.resetAllMocks()
  })

  it('loads the role of the current trip for every page below', async () => {
    vi.mocked(fetchTripAccess).mockResolvedValue({ role: 'Viewer' })
    const { access } = mountWith('trip-1')
    await flushPromises()

    expect(fetchTripAccess).toHaveBeenCalledWith('trip-1')
    expect(access().role.value).toBe('Viewer')
    expect(access().canEdit.value).toBe(false)
    expect(access().isOwner.value).toBe(false)
  })

  it('follows the trip that is open', async () => {
    vi.mocked(fetchTripAccess).mockResolvedValueOnce({ role: 'Owner' })
    vi.mocked(fetchTripAccess).mockResolvedValueOnce({ role: 'Editor' })
    const { access, id } = mountWith('trip-1')
    await flushPromises()
    expect(access().isOwner.value).toBe(true)

    id.value = 'trip-2'
    await flushPromises()
    expect(access().role.value).toBe('Editor')
    expect(access().canEdit.value).toBe(true)

    id.value = null
    await flushPromises()
    expect(access().role.value).toBeNull()
    expect(fetchTripAccess).toHaveBeenCalledTimes(2)
  })

  it('allows editing when the role cannot be loaded and lets the server decide', async () => {
    vi.mocked(fetchTripAccess).mockRejectedValue(new ApiError('Not found', 404))
    const { access } = mountWith('trip-1')
    await flushPromises()

    expect(access().role.value).toBeNull()
    expect(access().canEdit.value).toBe(true)
  })

  it('gives full access to components used outside a trip', () => {
    const Lone = defineComponent({
      setup() {
        const access = useTripAccess()
        return () => h('span', String(access.canEdit.value))
      },
    })

    expect(mount(Lone).text()).toBe('true')
  })
})
