import { afterEach, beforeEach, describe, expect, it, vi, type Mock } from 'vitest'
import { flushPromises, mount, RouterLinkStub, type VueWrapper } from '@vue/test-utils'
import { createPinia } from 'pinia'
import { routerKey, type Router } from 'vue-router'
import { fetchProviders, googleSignInUrl, register, signIn } from '@/api/auth'
import { ApiError } from '@/api/http'
import type { User } from '@/types/auth'
import { loadPage } from '@/utils/navigation'
import LoginView from '../LoginView.vue'

vi.mock('@/api/auth')
vi.mock('@/utils/navigation', async (importOriginal) => ({
  ...(await importOriginal<typeof import('@/utils/navigation')>()),
  loadPage: vi.fn<(url: string) => void>(),
}))

const mia: User = { id: 'u1', email: 'mia@example.test', name: 'Mia' }

let wrapper: VueWrapper | null = null
let router: { replace: Mock<Router['replace']> }

async function mountLogin(props: Record<string, unknown> = {}, google = false) {
  vi.mocked(fetchProviders).mockResolvedValue({ google })
  router = { replace: vi.fn<Router['replace']>() }
  wrapper = mount(LoginView, {
    props,
    global: {
      plugins: [createPinia()],
      provide: { [routerKey as symbol]: router as unknown as Router },
      stubs: { RouterLink: RouterLinkStub },
    },
  })
  await flushPromises()
  return wrapper
}

async function fill(view: VueWrapper, values: Record<string, string>) {
  for (const [field, value] of Object.entries(values)) {
    await view.find(`[data-testid="auth-${field}"]`).setValue(value)
  }
}

describe('LoginView', () => {
  beforeEach(() => {
    vi.resetAllMocks()
  })

  afterEach(() => {
    wrapper?.unmount()
    wrapper = null
  })

  it('signs in and goes back to the page the user wanted', async () => {
    vi.mocked(signIn).mockResolvedValue(mia)
    const view = await mountLogin({ returnUrl: '/trips/abc' })

    expect(view.find('h1').text()).toBe('Welcome back')
    expect(view.find('[data-testid="auth-name"]').exists()).toBe(false)
    await fill(view, { email: ' mia@example.test ', password: 'secret' })
    await view.find('form').trigger('submit')
    await flushPromises()

    expect(signIn).toHaveBeenCalledWith({ email: 'mia@example.test', password: 'secret' })
    expect(router.replace).toHaveBeenCalledWith('/trips/abc')
  })

  it('goes home when there is no safe return address', async () => {
    vi.mocked(signIn).mockResolvedValue(mia)
    const view = await mountLogin({ returnUrl: 'https://evil.example' })

    await fill(view, { email: 'mia@example.test', password: 'secret' })
    await view.find('form').trigger('submit')
    await flushPromises()

    expect(router.replace).toHaveBeenCalledWith('/')
  })

  it('shows why signing in failed and stays on the page', async () => {
    vi.mocked(signIn).mockRejectedValue(new ApiError('Invalid', 401, 'invalidCredentials'))
    const view = await mountLogin()

    await fill(view, { email: 'mia@example.test', password: 'wrong' })
    await view.find('form').trigger('submit')
    await flushPromises()

    expect(view.find('[data-testid="auth-error"]').text()).toBe(
      'The email or password is incorrect.',
    )
    expect(router.replace).not.toHaveBeenCalled()
  })

  it('switches to registration and creates an account', async () => {
    vi.mocked(register).mockResolvedValue(mia)
    const view = await mountLogin()

    await view.find('[data-testid="auth-mode-register"]').trigger('click')
    expect(view.find('h1').text()).toBe('Create your account')
    expect(view.find('[data-testid="auth-submit"]').text()).toBe('Create account')
    await fill(view, { name: 'Mia ', email: 'mia@example.test', password: 'a long password' })
    await view.find('form').trigger('submit')
    await flushPromises()

    expect(register).toHaveBeenCalledWith({
      name: 'Mia',
      email: 'mia@example.test',
      password: 'a long password',
    })
    expect(router.replace).toHaveBeenCalledWith('/')
  })

  it('explains that the email is already taken', async () => {
    vi.mocked(register).mockRejectedValue(new ApiError('Taken', 400, 'emailTaken'))
    const view = await mountLogin()

    await view.find('[data-testid="auth-mode-register"]').trigger('click')
    await fill(view, { name: 'Mia', email: 'mia@example.test', password: 'a long password' })
    await view.find('form').trigger('submit')
    await flushPromises()

    expect(view.find('[data-testid="auth-error"]').text()).toContain('already exists')
    await view.find('[data-testid="auth-mode-sign-in"]').trigger('click')
    expect(view.find('[data-testid="auth-error"]').exists()).toBe(false)
  })

  it('offers Google only when the server supports it', async () => {
    const without = await mountLogin()
    expect(without.find('[data-testid="google-sign-in"]').exists()).toBe(false)
    without.unmount()

    vi.mocked(googleSignInUrl).mockReturnValue('/api/auth/google?returnUrl=%2Ftrips')
    const view = await mountLogin({ returnUrl: '/trips' }, true)
    await view.find('[data-testid="google-sign-in"]').trigger('click')

    expect(googleSignInUrl).toHaveBeenCalledWith('/trips')
    expect(loadPage).toHaveBeenCalledWith('/api/auth/google?returnUrl=%2Ftrips')
  })

  it('tells the user when Google sign-in did not work', async () => {
    const view = await mountLogin({ failure: 'google' })

    expect(view.find('[data-testid="google-error"]').text()).toContain('Google did not work')
  })

  it('links to resetting a forgotten password only when signing in', async () => {
    const view = await mountLogin()

    expect(view.findComponent(RouterLinkStub).props('to')).toEqual({ name: 'forgot-password' })
    expect(view.find('[data-testid="forgot-password"]').text()).toBe('Forgot password?')

    await view.find('[data-testid="auth-mode-register"]').trigger('click')
    expect(view.find('[data-testid="forgot-password"]').exists()).toBe(false)
  })
})
