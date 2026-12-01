<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { LOCALES, setLocale, type Locale } from '@/i18n'

const NAMES: Record<Locale, string> = { 'zh-TW': '中', en: 'EN' }
const FULL_NAMES: Record<Locale, string> = { 'zh-TW': '中文', en: 'English' }

const { t, locale } = useI18n()
</script>

<template>
  <div
    class="language-switch"
    role="group"
    :aria-label="t('common.language.label')"
    data-testid="language-switch"
  >
    <button
      v-for="option in LOCALES"
      :key="option"
      type="button"
      class="option"
      :class="{ active: locale === option }"
      :aria-pressed="locale === option"
      :aria-label="FULL_NAMES[option]"
      :lang="option"
      :data-testid="`language-${option}`"
      @click="setLocale(option)"
    >
      {{ NAMES[option] }}
    </button>
  </div>
</template>

<style scoped>
.language-switch {
  display: inline-flex;
  flex-shrink: 0;
  gap: 0.1rem;
  padding: 0.15rem;
  background: rgb(27 36 49 / 0.06);
  border-radius: 999px;
}

.option {
  min-width: 1.85rem;
  min-height: 1.85rem;
  padding: 0.2rem 0.4rem;
  font: inherit;
  font-size: 0.76rem;
  font-weight: 700;
  color: var(--color-muted);
  background: transparent;
  border: 0;
  border-radius: 999px;
  cursor: pointer;
}

.option:focus {
  outline: none;
}

.option:focus-visible {
  box-shadow: inset 0 0 0 2px var(--color-primary);
}

.option:hover {
  color: var(--color-text);
}

.option.active {
  color: var(--color-primary);
  background: #fff;
  box-shadow: var(--shadow-sm);
}

.option.active:focus-visible {
  box-shadow:
    inset 0 0 0 2px var(--color-primary),
    var(--shadow-sm);
}
</style>
