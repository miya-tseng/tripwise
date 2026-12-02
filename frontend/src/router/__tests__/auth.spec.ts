import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { flushPromises } from '@vue/test-utils'
import { createPinia, setActivePinia } from 'pinia'
import { createMemoryHistory, createRouter, type Router } from 'vue-router'
import { defineComponent } from 'vue'
import { fetchMe } from '@/api/auth'
import { ApiError, onUnauthorized, request } from '@/api/http'
import { useAuthStore } from '@/stores/auth'
import type { User } from '@/types/auth'
import { installAuth } from '../auth'

vi.mock('@/api/auth')

const mia: User = { id: 'u1', email: 'mia@example.test', name: 'Mia' }
const Page = defineComponent({ render: () => null })

function makeRouter(): Router {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/', name: 'home', component: Page },
      { path: '/login', name: 'login', component: Page },
      { path: '/trips', name: 'all-trips', component: Page },
      { path: '/trips/:id', name: 'trip-schedule', component: Page },
      { path: '/join/:token', name: 'join', component: Page },
      { path: '/forgot-password', name: 'forgot-password', component: Page, meta: { guest: true } },
      { path: '/reset-password', name: 'reset-password', component: Page, meta: { guest: true } },
    ],
  })
  installAuth(router)
  return router
}

function signedIn() {
  vi.mocked(fetchMe).mockResolvedValue(mia)
}

function signedOut() {
  vi.mocked(fetchMe).mockRejectedValue(new ApiError('Unauthorized', 401))
}

describe('auth routing', () => {
  const fetchMock = vi.fn<typeof fetch>()

  beforeEach(() => {
    vi.resetAllMocks()
    setActivePinia(createPinia())
    vi.stubGlobal('fetch', fetchMock)
  })

  afterEach(() => {
    onUnauthorized(null)
    fetchMock.mockReset()
    vi.unstubAllGlobals()
  })

  it('sends a signed-out visitor to sign in and remembers where they were going', async () => {
    signedOut()
    const router = makeRouter()

    await router.push('/trips/abc?day=2')

    expect(router.currentRoute.value.name).toBe('login')
    expect(router.currentRoute.value.query.returnUrl).toBe('/trips/abc?day=2')
  })

  it('does not add a return address for the home page', async () => {
    signedOut()
    const router = makeRouter()

    await router.push('/')

    expect(router.currentRoute.value.fullPath).toBe('/login')
  })

  it('asks for sign-in before joining a trip and comes back to the invite', async () => {
    signedOut()
    const router = makeRouter()

    await router.push('/join/token-1')

    expect(router.currentRoute.value.name).toBe('login')
    expect(router.currentRoute.value.query.returnUrl).toBe('/join/token-1')
  })

  it('lets a signed-in user through and loads the user only once', async () => {
    signedIn()
    const router = makeRouter()

    await router.push('/trips')
    await router.push('/')

    expect(router.currentRoute.value.name).toBe('home')
    expect(fetchMe).toHaveBeenCalledTimes(1)
  })

  it('sends a signed-in user away from the sign-in page', async () => {
    signedIn()
    const router = makeRouter()

    await router.push('/login')
    expect(router.currentRoute.value.name).toBe('home')

    await router.push('/login?returnUrl=%2Ftrips')
    expect(router.currentRoute.value.fullPath).toBe('/trips')
  })

  it('ignores a return address that leaves the site', async () => {
    signedIn()
    const router = makeRouter()

    await router.push('/login?returnUrl=%2F%2Fevil.example')

    expect(router.currentRoute.value.name).toBe('home')
  })

  it('goes to sign in when any request answers 401', async () => {
    signedIn()
    const router = makeRouter()
    await router.push('/trips/abc')
    fetchMock.mockResolvedValue(new Response(null, { status: 401 }))

    await expect(request('/api/trips/abc')).rejects.toMatchObject({ status: 401 })
    await flushPromises()

    expect(useAuthStore().status).toBe('signed-out')
    expect(router.currentRoute.value.name).toBe('login')
    expect(router.currentRoute.value.query.returnUrl).toBe('/trips/abc')
  })

  it('stays on the sign-in page when the password is wrong', async () => {
    signedOut()
    const router = makeRouter()
    await router.push('/login?returnUrl=%2Ftrips')
    fetchMock.mockResolvedValue(
      new Response(JSON.stringify({ code: 'invalidCredentials' }), { status: 401 }),
    )

    await expect(request('/api/auth/login', { method: 'POST' })).rejects.toMatchObject({
      code: 'invalidCredentials',
    })
    await flushPromises()

    expect(router.currentRoute.value.fullPath).toBe('/login?returnUrl=%2Ftrips')
  })

  it('lets a signed-out visitor reset a forgotten password', async () => {
    signedOut()
    const router = makeRouter()

    await router.push('/forgot-password')
    expect(router.currentRoute.value.name).toBe('forgot-password')

    await router.push('/reset-password?user=u1&token=t1')
    expect(router.currentRoute.value.fullPath).toBe('/reset-password?user=u1&token=t1')
  })

  it('stays on the reset page when another request there answers 401', async () => {
    signedOut()
    const router = makeRouter()
    await router.push('/reset-password?user=u1&token=t1')
    fetchMock.mockResolvedValue(new Response(null, { status: 401 }))

    await expect(request('/api/planner/conversation')).rejects.toMatchObject({ status: 401 })
    await flushPromises()

    expect(router.currentRoute.value.name).toBe('reset-password')
  })
})
