import type {
  AuthProviders,
  RegisterInput,
  ResetPasswordInput,
  SignInInput,
  User,
} from '@/types/auth'
import { jsonBody, request } from './http'

const baseUrl = '/api/auth'

export async function fetchMe(): Promise<User> {
  const response = await request(`${baseUrl}/me`)
  return response.json()
}

export async function signIn(input: SignInInput): Promise<User> {
  const response = await request(`${baseUrl}/login`, jsonBody('POST', input))
  return response.json()
}

export async function register(input: RegisterInput): Promise<User> {
  const response = await request(`${baseUrl}/register`, jsonBody('POST', input))
  return response.json()
}

export async function signOut(): Promise<void> {
  await request(`${baseUrl}/logout`, { method: 'POST' })
}

export async function requestPasswordReset(email: string, locale: string): Promise<void> {
  await request(`${baseUrl}/forgot-password`, jsonBody('POST', { email, locale }))
}

export async function resetPassword(input: ResetPasswordInput): Promise<User> {
  const response = await request(`${baseUrl}/reset-password`, jsonBody('POST', input))
  return response.json()
}

export async function fetchProviders(): Promise<AuthProviders> {
  const response = await request(`${baseUrl}/providers`)
  return response.json()
}

export function googleSignInUrl(returnUrl: string): string {
  return `${baseUrl}/google?returnUrl=${encodeURIComponent(returnUrl)}`
}
