import { currentLocale } from '@/i18n'

const dateFormats = new Map<string, Intl.DateTimeFormat>()

export function dateFormat(options: Intl.DateTimeFormatOptions): Intl.DateTimeFormat {
  const locale = currentLocale()
  const key = `${locale}|${JSON.stringify(options)}`
  let format = dateFormats.get(key)

  if (!format) {
    format = new Intl.DateTimeFormat(locale, options)
    dateFormats.set(key, format)
  }

  return format
}

const displayNames = new Map<string, Intl.DisplayNames>()

export function currencyDisplayNames(): Intl.DisplayNames {
  const locale = currentLocale()
  let names = displayNames.get(locale)

  if (!names) {
    names = new Intl.DisplayNames([locale], { type: 'currency' })
    displayNames.set(locale, names)
  }

  return names
}
