import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { flushPromises, mount, type DOMWrapper, type VueWrapper } from '@vue/test-utils'
import { ApiError } from '@/api/http'
import {
  changeMemberRole,
  createInvite,
  fetchInvite,
  fetchMembers,
  removeMember,
  turnOffInvite,
} from '@/api/sharing'
import type { TripMember, TripRole } from '@/types/sharing'
import ConfirmDialog from '../ConfirmDialog.vue'
import ShareTripDialog from '../ShareTripDialog.vue'

vi.mock('@/api/sharing', async (importOriginal) => {
  const actual = await importOriginal<typeof import('@/api/sharing')>()
  return {
    inviteUrl: actual.inviteUrl,
    fetchMembers: vi.fn<typeof actual.fetchMembers>(),
    fetchInvite: vi.fn<typeof actual.fetchInvite>(),
    createInvite: vi.fn<typeof actual.createInvite>(),
    turnOffInvite: vi.fn<typeof actual.turnOffInvite>(),
    changeMemberRole: vi.fn<typeof actual.changeMemberRole>(),
    removeMember: vi.fn<typeof actual.removeMember>(),
  }
})

const owner: TripMember = {
  userId: 'u1',
  name: 'Mia',
  email: 'mia@example.test',
  role: 'Owner',
  isYou: true,
}
const ken: TripMember = {
  userId: 'u2',
  name: 'Ken',
  email: 'ken@example.test',
  role: 'Editor',
  isYou: false,
}

let wrapper: VueWrapper | null = null

async function mountDialog(role: TripRole, members: TripMember[] = [owner, ken]) {
  vi.mocked(fetchMembers).mockResolvedValue(members)
  wrapper = mount(ShareTripDialog, {
    props: { open: true, tripId: 'trip-1', tripName: 'Kyoto', role },
    attachTo: document.body,
  })
  await flushPromises()
  return wrapper
}

function find(view: VueWrapper, testid: string) {
  return view.find(`[data-testid="${testid}"]`)
}

async function choose(select: DOMWrapper<Element>, index: number) {
  await select.find('[data-testid="select-trigger"]').trigger('click')
  await select.findAll('[data-testid="select-option"]')[index]!.trigger('click')
  await flushPromises()
}

function linkFor(token: string) {
  return `${window.location.origin}/join/${token}`
}

describe('ShareTripDialog', () => {
  const writeText = vi.fn<(text: string) => Promise<void>>()

  beforeEach(() => {
    vi.resetAllMocks()
    writeText.mockResolvedValue()
    Object.defineProperty(navigator, 'clipboard', {
      value: { writeText },
      configurable: true,
    })
  })

  afterEach(() => {
    wrapper?.unmount()
    wrapper = null
  })

  it('lists the members with their roles and marks the user', async () => {
    vi.mocked(fetchInvite).mockResolvedValue(null)
    const view = await mountDialog('Owner')

    const rows = view.findAll('[data-testid="member"]')
    expect(rows).toHaveLength(2)
    expect(rows[0]!.text()).toContain('Mia')
    expect(rows[0]!.find('[data-testid="member-you"]').text()).toBe('(you)')
    expect(rows[0]!.find('[data-testid="member-role"]').text()).toBe('Owner')
    expect(rows[1]!.text()).toContain('ken@example.test')
    expect(rows[1]!.find('[data-testid="select-trigger"]').text()).toContain('Editor')
  })

  it('creates a viewer link by default and copies it', async () => {
    vi.mocked(fetchInvite).mockResolvedValue(null)
    vi.mocked(createInvite).mockResolvedValue({ token: 'tok-1', role: 'Viewer' })
    const view = await mountDialog('Owner')

    expect(find(view, 'invite-url').exists()).toBe(false)
    await find(view, 'create-invite').trigger('click')
    await flushPromises()

    expect(createInvite).toHaveBeenCalledWith('trip-1', 'Viewer')
    expect((find(view, 'invite-url').element as HTMLInputElement).value).toBe(linkFor('tok-1'))

    await find(view, 'copy-invite').trigger('click')
    await flushPromises()

    expect(writeText).toHaveBeenCalledWith(linkFor('tok-1'))
    expect(find(view, 'copy-invite').text()).toBe('Copied')
    expect(find(view, 'invite-copied').text()).toBe('Copied')
  })

  it('creates an editor link when editor is chosen first', async () => {
    vi.mocked(fetchInvite).mockResolvedValue(null)
    vi.mocked(createInvite).mockResolvedValue({ token: 'tok-2', role: 'Editor' })
    const view = await mountDialog('Owner')

    await choose(find(view, 'invite-role'), 0)
    expect(createInvite).not.toHaveBeenCalled()
    await find(view, 'create-invite').trigger('click')
    await flushPromises()

    expect(createInvite).toHaveBeenCalledWith('trip-1', 'Editor')
  })

  it('makes a new link when the role of an existing link changes', async () => {
    vi.mocked(fetchInvite).mockResolvedValue({ token: 'old', role: 'Editor' })
    vi.mocked(createInvite).mockResolvedValue({ token: 'new', role: 'Viewer' })
    const view = await mountDialog('Owner')

    expect(find(view, 'invite-role').find('[data-testid="select-trigger"]').text()).toContain(
      'Editor',
    )
    await choose(find(view, 'invite-role'), 1)

    expect(createInvite).toHaveBeenCalledWith('trip-1', 'Viewer')
    expect((find(view, 'invite-url').element as HTMLInputElement).value).toBe(linkFor('new'))
    expect(find(view, 'invite-replaced').exists()).toBe(true)
  })

  it('turns the link off', async () => {
    vi.mocked(fetchInvite).mockResolvedValue({ token: 'old', role: 'Viewer' })
    vi.mocked(turnOffInvite).mockResolvedValue()
    const view = await mountDialog('Owner')

    await find(view, 'turn-off-invite').trigger('click')
    await flushPromises()

    expect(turnOffInvite).toHaveBeenCalledWith('trip-1')
    expect(find(view, 'invite-url').exists()).toBe(false)
    expect(find(view, 'create-invite').exists()).toBe(true)
  })

  it('changes the role of a member', async () => {
    vi.mocked(fetchInvite).mockResolvedValue(null)
    vi.mocked(changeMemberRole).mockResolvedValue()
    const view = await mountDialog('Owner')

    await choose(find(view, 'member-role-select'), 1)

    expect(changeMemberRole).toHaveBeenCalledWith('trip-1', 'u2', 'Viewer')
    expect(
      find(view, 'member-role-select').find('[data-testid="select-trigger"]').text(),
    ).toContain('Viewer')
  })

  it('removes a member after confirming', async () => {
    vi.mocked(fetchInvite).mockResolvedValue(null)
    vi.mocked(removeMember).mockResolvedValue()
    const view = await mountDialog('Owner')

    await find(view, 'remove-member').trigger('click')
    const confirm = view.findAllComponents(ConfirmDialog)[0]!
    expect(confirm.props('message')).toBe('Ken will no longer see this trip.')
    confirm.vm.$emit('confirm')
    await flushPromises()

    expect(removeMember).toHaveBeenCalledWith('trip-1', 'u2')
    expect(view.findAll('[data-testid="member"]')).toHaveLength(1)
  })

  it('shows the server error when a sharing action is refused', async () => {
    vi.mocked(fetchInvite).mockResolvedValue(null)
    vi.mocked(createInvite).mockRejectedValue(new ApiError('Forbidden', 403, 'tripOwnerOnly'))
    const view = await mountDialog('Owner')

    await find(view, 'create-invite').trigger('click')
    await flushPromises()

    expect(find(view, 'share-error').text()).toContain('Only the trip owner can do this.')
  })

  it('shows members read-only to someone who is not the owner and lets them leave', async () => {
    vi.mocked(removeMember).mockResolvedValue()
    const view = await mountDialog('Viewer', [
      { ...owner, isYou: false },
      { ...ken, role: 'Viewer', isYou: true },
    ])

    expect(fetchInvite).not.toHaveBeenCalled()
    expect(find(view, 'invite-section').exists()).toBe(false)
    expect(find(view, 'member-role-select').exists()).toBe(false)
    expect(find(view, 'remove-member').exists()).toBe(false)
    expect(view.find('h2').text()).toBe('Who is on this trip')
    expect(view.findAll('[data-testid="member-role"]').map((role) => role.text())).toEqual([
      'Owner',
      'Viewer',
    ])

    await find(view, 'leave-trip').trigger('click')
    view.findAllComponents(ConfirmDialog)[1]!.vm.$emit('confirm')
    await flushPromises()

    expect(removeMember).toHaveBeenCalledWith('trip-1', 'u2')
    expect(view.emitted('left')).toHaveLength(1)
  })

  it('does not offer leaving to the owner', async () => {
    vi.mocked(fetchInvite).mockResolvedValue(null)
    const view = await mountDialog('Owner')

    expect(find(view, 'leave-trip').exists()).toBe(false)
  })
})
