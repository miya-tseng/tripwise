<script setup lang="ts">
import { RouterLink } from 'vue-router'
import { useI18n } from 'vue-i18n'
import AppLogo from '@/components/AppLogo.vue'
import AccountMenu from '@/components/AccountMenu.vue'
import LanguageSwitch from '@/components/LanguageSwitch.vue'

const { t } = useI18n()
</script>

<template>
  <header class="app-bar" data-testid="app-bar">
    <div class="bar">
      <RouterLink to="/" class="brand" :aria-label="t('nav.brandHome')">
        <AppLogo :size="34" />
        <span class="wordmark">
          <span class="wordmark-name">TripWise</span>
          <span class="wordmark-tag">{{ t('nav.tagline') }}</span>
        </span>
      </RouterLink>
      <div class="actions">
        <slot />
        <LanguageSwitch class="bar-language" />
        <AccountMenu class="bar-account" />
      </div>
    </div>
  </header>
</template>

<style scoped>
.bar-language,
.bar-account {
  display: none;
}

@media (max-width: 720px) {
  .bar-language,
  .bar-account {
    display: inline-flex;
  }
}

.app-bar {
  position: sticky;
  top: 0;
  z-index: 40;
  background: rgb(245 242 236 / 0.78);
  border-bottom: 1px solid rgb(213 205 189 / 0.6);
  backdrop-filter: saturate(1.5) blur(14px);
}

.bar {
  max-width: 1040px;
  margin: 0 auto;
  display: flex;
  align-items: center;
  gap: 1rem;
  padding: 0.7rem clamp(1rem, 3.5vw, 2.75rem);
}

.brand {
  display: inline-flex;
  align-items: center;
  gap: 0.7rem;
  color: inherit;
  text-decoration: none;
}

.wordmark {
  display: flex;
  flex-direction: column;
  line-height: 1.1;
}

.wordmark-name {
  font-family: var(--font-display);
  font-size: 1.35rem;
  font-weight: 700;
  letter-spacing: -0.01em;
}

.wordmark-tag {
  font-size: 0.72rem;
  color: var(--color-muted);
  letter-spacing: 0.02em;
}

.actions {
  margin-left: auto;
  display: flex;
  align-items: center;
  gap: 0.5rem;
}

@media (max-width: 560px) {
  .wordmark-tag {
    display: none;
  }
}
</style>
