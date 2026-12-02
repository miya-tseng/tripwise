import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { flushPromises, mount, type VueWrapper } from '@vue/test-utils'
import { createPinia, setActivePinia } from 'pinia'
import { signIn, signOut } from '@/api/auth'
import { useAuthStore } from '@/stores/auth'
import { loadPage } from '@/utils/navigation'
import AccountMenu from '../AccountMenu.vue'

vi.mock('@/api/auth')
vi.mock('@/utils/navigation', async (importOriginal) => ({
  ...(await importOriginal<typeof import('@/utils/navigation')>()),
  loadPage: vi.fn<(url: string) => void>(),
}))

let wrapper: VueWrapper | null = null

describe('AccountMenu', () => {
  beforeEach(() => {
    vi.resetAllMocks()
    setActivePinia(createPinia())
  })

  afterEach(() => {
    wrapper?.unmount()
    wrapper = null
  })

  it('shows nothing until someone is signed in', () => {
    wrapper = mount(AccountMenu)

    expect(wrapper.find('[data-testid="account-menu"]').exists()).toBe(false)
  })

  it('shows the signed-in name and signs out', async () => {
    vi.mocked(signIn).mockResolvedValue({ id: 'u1', email: 'mia@example.test', name: 'mia' })
    vi.mocked(signOut).mockResolvedValue()
    await useAuthStore().login({ email: 'mia@example.test', password: 'secret' })
    wrapper = mount(AccountMenu, { props: { placement: 'side' }, attachTo: document.body })

    const button = wrapper.find('[data-testid="account-menu"]')
    expect(button.attributes('aria-label')).toBe('Account: mia')
    expect(button.find('.avatar').text()).toBe('M')
    expect(wrapper.find('[data-testid="account-name"]').text()).toBe('mia')

    await button.trigger('click')
    expect(wrapper.find('[data-testid="account-email"]').text()).toBe('mia@example.test')
    await wrapper.find('[data-testid="sign-out"]').trigger('click')
    await flushPromises()

    expect(signOut).toHaveBeenCalled()
    expect(useAuthStore().signedIn).toBe(false)
    expect(loadPage).toHaveBeenCalledWith('/login')
  })
})
