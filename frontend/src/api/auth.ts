import type { AuthProviders, RegisterInput, SignInInput, User } from '@/types/auth'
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

export async function fetchProviders(): Promise<AuthProviders> {
  const response = await request(`${baseUrl}/providers`)
  return response.json()
}

export function googleSignInUrl(returnUrl: string): string {
  return `${baseUrl}/google?returnUrl=${encodeURIComponent(returnUrl)}`
}
