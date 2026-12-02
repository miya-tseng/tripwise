import { computed, ref } from 'vue'
import { defineStore } from 'pinia'
import {
  fetchMe,
  register as registerRequest,
  resetPassword as resetPasswordRequest,
  signIn,
  signOut,
} from '@/api/auth'
import type { RegisterInput, ResetPasswordInput, SignInInput, User } from '@/types/auth'
import { errorMessage } from '@/utils/errors'

export type AuthStatus = 'unknown' | 'signed-in' | 'signed-out'

export const useAuthStore = defineStore('auth', () => {
  const user = ref<User | null>(null)
  const status = ref<AuthStatus>('unknown')
  const submitting = ref(false)
  const error = ref<string | null>(null)
  let loading: Promise<void> | null = null

  const signedIn = computed(() => status.value === 'signed-in')

  function setUser(me: User | null): void {
    user.value = me
    status.value = me ? 'signed-in' : 'signed-out'
  }

  async function loadMe(): Promise<void> {
    try {
      setUser(await fetchMe())
    } catch {
      setUser(null)
    }
  }

  function load(): Promise<void> {
    if (status.value !== 'unknown') {
      return Promise.resolve()
    }

    loading ??= loadMe().finally(() => {
      loading = null
    })
    return loading
  }

  async function submit(action: () => Promise<User>): Promise<boolean> {
    submitting.value = true
    error.value = null

    try {
      setUser(await action())
      return true
    } catch (e) {
      error.value = errorMessage(e)
      return false
    } finally {
      submitting.value = false
    }
  }

  function login(input: SignInInput): Promise<boolean> {
    return submit(() => signIn(input))
  }

  function register(input: RegisterInput): Promise<boolean> {
    return submit(() => registerRequest(input))
  }

  function resetPassword(input: ResetPasswordInput): Promise<boolean> {
    return submit(() => resetPasswordRequest(input))
  }

  async function logout(): Promise<void> {
    await signOut().catch(() => undefined)
    setUser(null)
  }

  function markSignedOut(): void {
    setUser(null)
  }

  function clearError(): void {
    error.value = null
  }

  return {
    user,
    status,
    submitting,
    error,
    signedIn,
    load,
    login,
    register,
    resetPassword,
    logout,
    markSignedOut,
    clearError,
  }
})
