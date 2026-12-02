import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { flushPromises, mount, RouterLinkStub, type VueWrapper } from '@vue/test-utils'
import { requestPasswordReset } from '@/api/auth'
import { ApiError } from '@/api/http'
import { i18n } from '@/i18n'
import ForgotPasswordView from '../ForgotPasswordView.vue'

vi.mock('@/api/auth')

let wrapper: VueWrapper | null = null

function mountForgot() {
  wrapper = mount(ForgotPasswordView, { global: { stubs: { RouterLink: RouterLinkStub } } })
  return wrapper
}

describe('ForgotPasswordView', () => {
  beforeEach(() => {
    vi.resetAllMocks()
  })

  afterEach(() => {
    wrapper?.unmount()
    wrapper = null
    i18n.global.locale.value = 'en'
  })

  it('sends the reset link in the page language and says to check the inbox', async () => {
    vi.mocked(requestPasswordReset).mockResolvedValue()
    const view = mountForgot()

    await view.find('[data-testid="forgot-email"]').setValue('  mia@example.test ')
    await view.find('[data-testid="forgot-form"]').trigger('submit')
    await flushPromises()

    expect(requestPasswordReset).toHaveBeenCalledWith('mia@example.test', 'en')
    expect(view.find('h1').text()).toBe('Check your email')
    expect(view.text()).toContain('If mia@example.test has an account, a reset link is on its way.')
    expect(view.find('[data-testid="forgot-form"]').exists()).toBe(false)
  })

  it('asks for the link in Chinese when the page is in Chinese', async () => {
    i18n.global.locale.value = 'zh-TW'
    vi.mocked(requestPasswordReset).mockResolvedValue()
    const view = mountForgot()

    await view.find('[data-testid="forgot-email"]').setValue('mia@example.test')
    await view.find('[data-testid="forgot-form"]').trigger('submit')
    await flushPromises()

    expect(requestPasswordReset).toHaveBeenCalledWith('mia@example.test', 'zh-TW')
    expect(view.find('h1').text()).toBe('請查看你的信箱')
  })

  it('stays on the form and explains when asking too often', async () => {
    vi.mocked(requestPasswordReset).mockRejectedValue(
      new ApiError('Too many', 429, 'tooManyRequests'),
    )
    const view = mountForgot()

    await view.find('[data-testid="forgot-email"]').setValue('mia@example.test')
    await view.find('[data-testid="forgot-form"]').trigger('submit')
    await flushPromises()

    expect(view.find('[data-testid="forgot-error"]').text()).toBe(
      'That was too many tries in a short time. Please wait a little and try again.',
    )
    expect(view.find('[data-testid="forgot-form"]').exists()).toBe(true)
  })

  it('leads back to sign in', () => {
    const view = mountForgot()

    expect(view.findComponent(RouterLinkStub).props('to')).toEqual({ name: 'login' })
  })
})
