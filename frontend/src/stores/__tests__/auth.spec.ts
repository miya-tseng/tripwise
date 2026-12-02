import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { fetchMe, register, signIn, signOut } from '@/api/auth'
import { ApiError } from '@/api/http'
import type { User } from '@/types/auth'
import { useAuthStore } from '../auth'

vi.mock('@/api/auth')

const mia: User = { id: 'u1', email: 'mia@example.test', name: 'Mia' }

describe('auth store', () => {
  beforeEach(() => {
    vi.resetAllMocks()
    setActivePinia(createPinia())
  })

  it('starts unknown and loads the signed-in user once', async () => {
    vi.mocked(fetchMe).mockResolvedValue(mia)
    const store = useAuthStore()

    expect(store.status).toBe('unknown')
    await Promise.all([store.load(), store.load()])
    await store.load()

    expect(fetchMe).toHaveBeenCalledTimes(1)
    expect(store.status).toBe('signed-in')
    expect(store.signedIn).toBe(true)
    expect(store.user).toEqual(mia)
  })

  it('is signed out when the server says 401', async () => {
    vi.mocked(fetchMe).mockRejectedValue(new ApiError('Unauthorized', 401))
    const store = useAuthStore()

    await store.load()

    expect(store.status).toBe('signed-out')
    expect(store.user).toBeNull()
  })

  it('signs in and keeps the user', async () => {
    vi.mocked(signIn).mockResolvedValue(mia)
    const store = useAuthStore()

    const ok = await store.login({ email: 'mia@example.test', password: 'secret' })

    expect(ok).toBe(true)
    expect(signIn).toHaveBeenCalledWith({ email: 'mia@example.test', password: 'secret' })
    expect(store.user).toEqual(mia)
    expect(store.status).toBe('signed-in')
  })

  it('shows a readable message when the password is wrong', async () => {
    vi.mocked(signIn).mockRejectedValue(new ApiError('Invalid', 401, 'invalidCredentials'))
    const store = useAuthStore()

    const ok = await store.login({ email: 'mia@example.test', password: 'nope' })

    expect(ok).toBe(false)
    expect(store.error).toBe('The email or password is incorrect.')
    expect(store.signedIn).toBe(false)
    expect(store.submitting).toBe(false)
  })

  it('registers and translates a weak password', async () => {
    vi.mocked(register).mockRejectedValueOnce(
      new ApiError('Weak', 400, 'weakPassword', { minLength: 8 }),
    )
    vi.mocked(register).mockResolvedValueOnce(mia)
    const store = useAuthStore()
    const input = { name: 'Mia', email: 'mia@example.test', password: 'short' }

    expect(await store.register(input)).toBe(false)
    expect(store.error).toBe('Choose a stronger password with at least 8 characters.')

    expect(await store.register({ ...input, password: 'long enough password' })).toBe(true)
    expect(store.error).toBeNull()
    expect(store.user).toEqual(mia)
  })

  it('signs out even when the server cannot be reached', async () => {
    vi.mocked(signIn).mockResolvedValue(mia)
    vi.mocked(signOut).mockRejectedValue(new ApiError('Cannot connect', 0))
    const store = useAuthStore()
    await store.login({ email: 'mia@example.test', password: 'secret' })

    await store.logout()

    expect(signOut).toHaveBeenCalled()
    expect(store.status).toBe('signed-out')
    expect(store.user).toBeNull()
  })
})
