import { ApiError } from '@/api/http'
import { t, te } from '@/i18n'

export function errorMessage(error: unknown, fallback?: string): string {
  if (error instanceof ApiError) {
    return apiErrorMessage(error)
  }

  return error instanceof Error ? error.message : (fallback ?? t('ui.genericError'))
}

function apiErrorMessage(error: ApiError): string {
  const key = `errors.${error.code}`

  if (!error.code || !te(key, 'en')) {
    return error.message
  }

  const values = { ...error.args, detail: error.message }
  const count = error.args.count

  return typeof count === 'number' ? t(key, values, count) : t(key, values)
}
