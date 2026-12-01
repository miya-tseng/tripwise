import { t } from '@/i18n'
import type { ActivityCategory, ActivityDetails, BookingStatus } from '@/types/activity'

export interface CategoryMeta {
  value: ActivityCategory
  label: string
  icon: string
}

export interface BookingStatusMeta {
  value: BookingStatus
  label: string
  tone: 'muted' | 'warning' | 'success'
}

function category(value: ActivityCategory, icon: string): CategoryMeta {
  return {
    value,
    get label() {
      return t(`activity.category.${value}`)
    },
    icon,
  }
}

function bookingStatus(value: BookingStatus, tone: BookingStatusMeta['tone']): BookingStatusMeta {
  return {
    value,
    get label() {
      return t(`activity.booking.${value}`)
    },
    tone,
  }
}

export const CATEGORIES: CategoryMeta[] = [
  category('Sightseeing', '🏯'),
  category('Food', '🍜'),
  category('Transport', '🚆'),
  category('Shopping', '🛍️'),
  category('Experience', '🎟️'),
  category('Other', '📌'),
]

export const BOOKING_STATUSES: BookingStatusMeta[] = [
  bookingStatus('NotNeeded', 'muted'),
  bookingStatus('ToBook', 'warning'),
  bookingStatus('Booked', 'success'),
  bookingStatus('Paid', 'success'),
]

export const BOOKING_OPTIONS = BOOKING_STATUSES.map((status) => ({
  value: status.value,
  get label() {
    return status.label
  },
}))

export const DEFAULT_DETAILS: ActivityDetails = {
  category: 'Other',
  bookingStatus: 'NotNeeded',
  notes: '',
  confirmationCode: '',
  link: null,
}

export function categoryMeta(category: ActivityCategory): CategoryMeta {
  return CATEGORIES.find((item) => item.value === category) ?? CATEGORIES[CATEGORIES.length - 1]!
}

export function bookingStatusMeta(status: BookingStatus): BookingStatusMeta {
  return BOOKING_STATUSES.find((item) => item.value === status) ?? BOOKING_STATUSES[0]!
}

export function linkError(link: string): string {
  const trimmed = link.trim()

  if (trimmed === '') {
    return ''
  }

  try {
    return new URL(trimmed).protocol === 'https:' ? '' : t('activity.linkError')
  } catch {
    return t('activity.linkError')
  }
}

export function notesPreview(notes: string, maxLength = 80): string {
  const firstLine = notes.split('\n')[0]?.trim() ?? ''
  return firstLine.length > maxLength ? `${firstLine.slice(0, maxLength).trimEnd()}…` : firstLine
}
