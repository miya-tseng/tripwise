import { t } from '@/i18n'

export function errorMessage(error: unknown, fallback?: string): string {
  return error instanceof Error ? error.message : (fallback ?? t('ui.genericError'))
}
