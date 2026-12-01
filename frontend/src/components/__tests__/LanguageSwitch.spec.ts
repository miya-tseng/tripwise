import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { mount } from '@vue/test-utils'
import LanguageSwitch from '../LanguageSwitch.vue'
import { i18n } from '@/i18n'
import { createMemoryStorage } from '@/test/memoryStorage'

describe('LanguageSwitch', () => {
  beforeEach(() => {
    vi.stubGlobal('localStorage', createMemoryStorage())
  })

  afterEach(() => {
    i18n.global.locale.value = 'en'
  })

  it('marks the current language', () => {
    const wrapper = mount(LanguageSwitch)

    expect(wrapper.get('[data-testid="language-en"]').attributes('aria-pressed')).toBe('true')
    expect(wrapper.get('[data-testid="language-zh-TW"]').attributes('aria-pressed')).toBe('false')
  })

  it('switches to Chinese and remembers it', async () => {
    const wrapper = mount(LanguageSwitch)

    await wrapper.get('[data-testid="language-zh-TW"]').trigger('click')

    expect(i18n.global.locale.value).toBe('zh-TW')
    expect(localStorage.getItem('tripwise.locale')).toBe('zh-TW')
    expect(document.documentElement.lang).toBe('zh-TW')
    expect(wrapper.get('[data-testid="language-zh-TW"]').attributes('aria-pressed')).toBe('true')
  })
})
