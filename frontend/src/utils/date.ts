import type { Locale } from 'date-fns'
import { zhTW } from 'date-fns/locale/zh-TW'
import type { AriaLabelsConfig } from '@vuepic/vue-datepicker'
import { currentLocale, t } from '@/i18n'
import { dateFormat } from '@/i18n/format'

const DATE_RANGE: Intl.DateTimeFormatOptions = {
  month: 'short',
  day: 'numeric',
  year: 'numeric',
  timeZone: 'UTC',
}

function parseIsoDate(value: string): Date {
  const [year = 0, month = 1, day = 1] = value.split('-').map(Number)
  return new Date(Date.UTC(year, month - 1, day))
}

const NUMERIC_DATE: Intl.DateTimeFormatOptions = {
  year: 'numeric',
  month: 'numeric',
  day: 'numeric',
  timeZone: 'UTC',
}

export function formatDateRange(start: string, end: string): string {
  if (currentLocale() !== 'en') {
    const format = dateFormat(NUMERIC_DATE)
    const first = format.format(parseIsoDate(start))
    return start === end ? first : `${first} - ${format.format(parseIsoDate(end))}`
  }

  return dateFormat(DATE_RANGE)
    .formatRange(parseIsoDate(start), parseIsoDate(end))
    .replace(/\s+/g, ' ')
}

const DAY_LABEL: Intl.DateTimeFormatOptions = {
  weekday: 'short',
  month: 'short',
  day: 'numeric',
  timeZone: 'UTC',
}

export function formatDayLabel(date: string): string {
  return dateFormat(DAY_LABEL).format(parseIsoDate(date))
}

const MONTH: Intl.DateTimeFormatOptions = { month: 'short', timeZone: 'UTC' }
const WEEKDAY: Intl.DateTimeFormatOptions = { weekday: 'short', timeZone: 'UTC' }

export interface DateParts {
  month: string
  day: number
  weekday: string
}

export function dateParts(date: string): DateParts {
  const parsed = parseIsoDate(date)
  return {
    month: dateFormat(MONTH).format(parsed),
    day: parsed.getUTCDate(),
    weekday: dateFormat(WEEKDAY).format(parsed),
  }
}

const millisecondsPerDay = 24 * 60 * 60 * 1000

export function countDays(start: string, end: string): number {
  return (parseIsoDate(end).getTime() - parseIsoDate(start).getTime()) / millisecondsPerDay + 1
}

export function addDays(date: string, days: number): string {
  const parsed = parseIsoDate(date)
  parsed.setUTCDate(parsed.getUTCDate() + days)
  return parsed.toISOString().slice(0, 10)
}

export interface DatePickerLanguage {
  locale: Locale | undefined
  ariaLabels: Partial<AriaLabelsConfig> | undefined
  inputFormat: string
  placeholder: string
}

export function datePickerLanguage(): DatePickerLanguage {
  const inputFormat = t('ui.datePicker.inputFormat')
  const placeholder = t('ui.datePicker.placeholder')

  if (currentLocale() === 'en') {
    return { locale: undefined, ariaLabels: undefined, inputFormat, placeholder }
  }

  return {
    locale: zhTW,
    ariaLabels: {
      toggleOverlay: t('ui.datePicker.toggleOverlay'),
      menu: t('ui.datePicker.menu'),
      input: t('ui.datePicker.input'),
      openYearsOverlay: t('ui.datePicker.openYearsOverlay'),
      openMonthsOverlay: t('ui.datePicker.openMonthsOverlay'),
      nextMonth: t('ui.datePicker.nextMonth'),
      prevMonth: t('ui.datePicker.prevMonth'),
      nextYear: t('ui.datePicker.nextYear'),
      prevYear: t('ui.datePicker.prevYear'),
      clearInput: t('ui.datePicker.clearInput'),
      calendarIcon: t('ui.datePicker.calendarIcon'),
    },
    inputFormat,
    placeholder,
  }
}
