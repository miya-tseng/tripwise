import { afterEach, beforeEach, describe, expect, it, vi, type Mock } from 'vitest'
import { flushPromises, mount, RouterLinkStub, type VueWrapper } from '@vue/test-utils'
import { createPinia } from 'pinia'
import { routerKey, type Router } from 'vue-router'
import { resetPassword } from '@/api/auth'
import { ApiError } from '@/api/http'
import { useAuthStore } from '@/stores/auth'
import type { User } from '@/types/auth'
import ResetPasswordView from '../ResetPasswordView.vue'

vi.mock('@/api/auth')

const mia: User = { id: 'u1', email: 'mia@example.test', name: 'Mia' }

let wrapper: VueWrapper | null = null
let router: { replace: Mock<Router['replace']> }

function mountReset(props: Record<string, unknown> = { user: 'u1', token: 'token-1' }) {
  router = { replace: vi.fn<Router['replace']>() }
  wrapper = mount(ResetPasswordView, {
    props,
    global: {
      plugins: [createPinia()],
      provide: { [routerKey as symbol]: router as unknown as Router },
      stubs: { RouterLink: RouterLinkStub },
    },
  })
  return wrapper
}

async function choose(view: VueWrapper, password: string) {
  await view.find('[data-testid="reset-password"]').setValue(password)
  await view.find('[data-testid="reset-form"]').trigger('submit')
  await flushPromises()
}

describe('ResetPasswordView', () => {
  beforeEach(() => {
    vi.resetAllMocks()
  })

  afterEach(() => {
    wrapper?.unmount()
    wrapper = null
  })

  it('saves the new password, signs in and goes home', async () => {
    vi.mocked(resetPassword).mockResolvedValue(mia)
    const view = mountReset()

    await choose(view, 'brand-new-pass')

    expect(resetPassword).toHaveBeenCalledWith({
      userId: 'u1',
      token: 'token-1',
      password: 'brand-new-pass',
    })
    expect(useAuthStore().user).toEqual(mia)
    expect(router.replace).toHaveBeenCalledWith({ name: 'home' })
  })

  it('offers a new link when this one no longer works', async () => {
    vi.mocked(resetPassword).mockRejectedValue(new ApiError('Invalid', 400, 'invalidResetLink'))
    const view = mountReset()

    await choose(view, 'brand-new-pass')

    expect(view.find('[data-testid="reset-error"]').text()).toBe(
      'This reset link does not work any more. Ask for a new one.',
    )
    expect(view.findComponent(RouterLinkStub).props('to')).toEqual({ name: 'forgot-password' })
    expect(view.find('[data-testid="reset-back"]').text()).toBe('Ask for a new link')
    expect(router.replace).not.toHaveBeenCalled()
  })

  it('explains a password that is too short', async () => {
    vi.mocked(resetPassword).mockRejectedValue(
      new ApiError('Weak', 400, 'weakPassword', { minLength: 8 }),
    )
    const view = mountReset()

    await choose(view, 'short')

    expect(view.find('[data-testid="reset-error"]').text()).toBe(
      'Choose a stronger password with at least 8 characters.',
    )
  })

  it('shows a broken link instead of the form when the link is incomplete', () => {
    const view = mountReset({ user: 'u1' })

    expect(view.find('[data-testid="reset-form"]').exists()).toBe(false)
    expect(view.find('[data-testid="reset-broken-link"]').text()).toBe(
      'This reset link does not work any more. Ask for a new one.',
    )
    expect(view.findComponent(RouterLinkStub).props('to')).toEqual({ name: 'forgot-password' })
  })
})
