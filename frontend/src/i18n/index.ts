import { createI18n } from 'vue-i18n'
import en from './locales/en'
import zhTW from './locales/zh-TW'

export const LOCALES = ['zh-TW', 'en'] as const
export type Locale = (typeof LOCALES)[number]
export const DEFAULT_LOCALE: Locale = 'zh-TW'

const LOCALE_KEY = 'tripwise.locale'

function isLocale(value: unknown): value is Locale {
  return LOCALES.includes(value as Locale)
}

export function savedLocale(): Locale {
  try {
    const value = localStorage.getItem(LOCALE_KEY)
    return isLocale(value) ? value : DEFAULT_LOCALE
  } catch {
    return DEFAULT_LOCALE
  }
}

export const i18n = createI18n<[typeof en], Locale, false>({
  legacy: false,
  locale: savedLocale(),
  fallbackLocale: 'en',
  messages: { en, 'zh-TW': zhTW },
})

export const t = i18n.global.t
export const te = i18n.global.te

export function currentLocale(): Locale {
  return i18n.global.locale.value
}

export function setLocale(locale: Locale): void {
  i18n.global.locale.value = locale

  try {
    localStorage.setItem(LOCALE_KEY, locale)
  } catch {
    return
  } finally {
    document.documentElement.lang = locale
  }
}
