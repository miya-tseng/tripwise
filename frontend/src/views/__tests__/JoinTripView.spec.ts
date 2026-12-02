import { afterEach, beforeEach, describe, expect, it, vi, type Mock } from 'vitest'
import { flushPromises, mount, RouterLinkStub, type VueWrapper } from '@vue/test-utils'
import { routerKey, type Router } from 'vue-router'
import { ApiError } from '@/api/http'
import { acceptInvite, fetchInvitePreview } from '@/api/sharing'
import type { InvitePreview } from '@/types/sharing'
import JoinTripView from '../JoinTripView.vue'

vi.mock('@/api/sharing')

const preview: InvitePreview = {
  tripId: 'trip-1',
  tripName: 'Kyoto in autumn',
  startDate: '2026-11-20',
  endDate: '2026-11-23',
  role: 'Viewer',
}

let wrapper: VueWrapper | null = null
let router: { replace: Mock<Router['replace']> }

async function mountJoin() {
  router = { replace: vi.fn<Router['replace']>() }
  wrapper = mount(JoinTripView, {
    props: { token: 'token-1' },
    global: {
      stubs: { RouterLink: RouterLinkStub },
      provide: { [routerKey as symbol]: router as unknown as Router },
    },
  })
  await flushPromises()
  return wrapper
}

describe('JoinTripView', () => {
  beforeEach(() => {
    vi.resetAllMocks()
  })

  afterEach(() => {
    wrapper?.unmount()
    wrapper = null
  })

  it('shows the trip, its dates and the role the user will get', async () => {
    vi.mocked(fetchInvitePreview).mockResolvedValue(preview)
    const view = await mountJoin()

    expect(fetchInvitePreview).toHaveBeenCalledWith('token-1')
    expect(view.find('[data-testid="join-trip-name"]').text()).toBe('Kyoto in autumn')
    expect(view.find('[data-testid="join-trip-dates"]').text()).toContain('Nov 20')
    expect(view.find('[data-testid="join-role"]').text()).toContain('You will join as Viewer')
    expect(view.find('[data-testid="join-trip"]').text()).toBe('Join trip')
  })

  it('joins and opens the trip', async () => {
    vi.mocked(fetchInvitePreview).mockResolvedValue(preview)
    vi.mocked(acceptInvite).mockResolvedValue({ tripId: 'trip-1', role: 'Viewer' })
    const view = await mountJoin()

    await view.find('[data-testid="join-trip"]').trigger('click')
    await flushPromises()

    expect(acceptInvite).toHaveBeenCalledWith('token-1')
    expect(router.replace).toHaveBeenCalledWith({
      name: 'trip-schedule',
      params: { id: 'trip-1' },
    })
  })

  it('explains when the link no longer works', async () => {
    vi.mocked(fetchInvitePreview).mockRejectedValue(
      new ApiError('Not found', 404, 'inviteNotFound'),
    )
    const view = await mountJoin()

    expect(view.find('[data-testid="join-error"]').text()).toContain('no longer works')
    expect(view.find('[data-testid="join-trip"]').exists()).toBe(false)
    expect(view.findComponent(RouterLinkStub).props('to')).toBe('/')
  })

  it('keeps the invite on screen when joining fails', async () => {
    vi.mocked(fetchInvitePreview).mockResolvedValue(preview)
    vi.mocked(acceptInvite).mockRejectedValue(new ApiError('Not found', 404, 'inviteNotFound'))
    const view = await mountJoin()

    await view.find('[data-testid="join-trip"]').trigger('click')
    await flushPromises()

    expect(view.find('[data-testid="join-error"]').text()).toContain('no longer works')
    expect(view.find('[data-testid="join-trip-name"]').exists()).toBe(true)
    expect(router.replace).not.toHaveBeenCalled()
  })
})
