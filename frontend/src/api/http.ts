const connectionErrorMessage = 'Cannot connect to the server.'
const connectionErrorCode = 'connectionFailed'
const gatewayErrorStatuses = [502, 503, 504]

const UNAUTHORIZED = 401
const AUTH_URL_PREFIX = '/api/auth/'

export type ErrorArguments = Record<string, string | number>

interface ProblemDetails {
  title?: string
  detail?: string
  errors?: Record<string, string[]>
  code?: string
  arguments?: ErrorArguments
}

export class ApiError extends Error {
  readonly status: number
  readonly code?: string
  readonly args: ErrorArguments

  constructor(message: string, status: number, code?: string, args: ErrorArguments = {}) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.code = code
    this.args = args
  }
}

async function toApiError(response: Response): Promise<ApiError> {
  const problem: ProblemDetails = await response.json().catch(() => ({}))

  if (gatewayErrorStatuses.includes(response.status) && !problem.detail) {
    return new ApiError(connectionErrorMessage, response.status, connectionErrorCode)
  }

  const validationMessages = Object.values(problem.errors ?? {}).flat()
  const message =
    validationMessages.join(' ') ||
    problem.detail ||
    problem.title ||
    `Request failed with status ${response.status}`

  return new ApiError(message, response.status, problem.code, problem.arguments)
}

type UnauthorizedHandler = () => void

let unauthorizedHandler: UnauthorizedHandler | null = null

export function onUnauthorized(handler: UnauthorizedHandler | null): void {
  unauthorizedHandler = handler
}

function isSignInRequest(url: string): boolean {
  return url.startsWith(AUTH_URL_PREFIX)
}

export async function request(url: string, init?: RequestInit): Promise<Response> {
  let response: Response

  try {
    response = init ? await fetch(url, init) : await fetch(url)
  } catch {
    throw new ApiError(connectionErrorMessage, 0, connectionErrorCode)
  }

  if (!response.ok) {
    if (response.status === UNAUTHORIZED && !isSignInRequest(url)) {
      unauthorizedHandler?.()
    }

    throw await toApiError(response)
  }

  return response
}

export function jsonBody(method: string, body: unknown): RequestInit {
  return {
    method,
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  }
}
