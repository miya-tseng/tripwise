export interface User {
  id: string
  email: string
  name: string
}

export interface SignInInput {
  email: string
  password: string
}

export interface RegisterInput extends SignInInput {
  name: string
}

export interface AuthProviders {
  google: boolean
}

export interface ResetPasswordInput {
  userId: string
  token: string
  password: string
}
