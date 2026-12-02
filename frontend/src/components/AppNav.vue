<script setup lang="ts">
import { RouterLink } from 'vue-router'
import { useI18n } from 'vue-i18n'
import LanguageSwitch from '@/components/LanguageSwitch.vue'

defineProps<{
  active: 'home' | 'all-trips'
}>()

const { t } = useI18n()
</script>

<template>
  <nav class="app-nav" :aria-label="t('nav.main')" data-testid="app-nav">
    <RouterLink
      :to="{ name: 'home' }"
      class="nav-item"
      :class="{ active: active === 'home' }"
      :aria-current="active === 'home' ? 'page' : undefined"
      data-testid="nav-home"
    >
      <span class="nav-icon" aria-hidden="true">🏠</span>
      <span class="nav-label">{{ t('nav.home') }}</span>
    </RouterLink>
    <RouterLink
      :to="{ name: 'home', query: { new: '1' } }"
      class="nav-item create"
      data-testid="nav-new-trip"
    >
      <span class="create-icon" aria-hidden="true">+</span>
      <span class="nav-label">{{ t('nav.newTrip') }}</span>
    </RouterLink>
    <RouterLink
      :to="{ name: 'all-trips' }"
      class="nav-item"
      :class="{ active: active === 'all-trips' }"
      :aria-current="active === 'all-trips' ? 'page' : undefined"
      data-testid="nav-all-trips"
    >
      <span class="nav-icon" aria-hidden="true">🧳</span>
      <span class="nav-label">{{ t('nav.allTrips') }}</span>
    </RouterLink>
    <LanguageSwitch class="nav-language" />
    <div v-if="$slots.default" class="nav-account">
      <slot />
    </div>
  </nav>
</template>

<style scoped>
.nav-language,
.nav-account {
  display: none;
}

@media (min-width: 721px) {
  .nav-language {
    display: inline-flex;
    align-self: center;
    margin-top: auto;
  }

  .nav-account {
    display: flex;
    justify-content: center;
    padding-top: 0.5rem;
    border-top: 1px solid var(--color-border);
  }
}

.app-nav {
  display: none;
}

@media (max-width: 720px) {
  .app-nav {
    position: fixed;
    inset: auto 0 0;
    z-index: 60;
    display: grid;
    grid-template-columns: repeat(3, 1fr);
    align-items: end;
    padding: 0.3rem 0.4rem calc(0.3rem + env(safe-area-inset-bottom));
    background: rgb(255 255 255 / 0.94);
    border-top: 1px solid var(--color-border);
    box-shadow: 0 -6px 20px -12px rgb(27 36 49 / 0.25);
    backdrop-filter: saturate(1.4) blur(12px);
  }

  .nav-item {
    display: flex;
    flex-direction: column;
    align-items: center;
    gap: 0.1rem;
    min-height: 3rem;
    padding: 0.3rem 0;
    font-size: 0.7rem;
    font-weight: 600;
    color: var(--color-muted);
    text-decoration: none;
    border-radius: 12px;
  }

  .nav-icon {
    font-size: 1.2rem;
    line-height: 1.3;
    filter: grayscale(1);
    opacity: 0.7;
  }

  .nav-item.active {
    color: var(--color-primary);
    background: var(--color-primary-soft);
  }

  .nav-item.active .nav-icon {
    filter: none;
    opacity: 1;
  }

  .create-icon {
    display: grid;
    place-items: center;
    width: 2.6rem;
    height: 2.6rem;
    margin-top: -1.1rem;
    font-size: 1.6rem;
    line-height: 1;
    color: #fff;
    background: linear-gradient(140deg, #2a6b5f 0%, #1a4f4a 100%);
    border: 3px solid #fff;
    border-radius: 50%;
    box-shadow: 0 8px 18px -8px rgb(31 92 86 / 0.7);
  }

  .create {
    color: var(--color-primary);
  }
}
@media (min-width: 721px) {
  .app-nav {
    position: fixed;
    inset: 0 auto 0 0;
    z-index: 60;
    display: flex;
    flex-direction: column;
    align-items: stretch;
    gap: 0.35rem;
    width: 5.5rem;
    padding: 1rem 0.5rem;
    background: rgb(255 255 255 / 0.7);
    border-right: 1px solid var(--color-border);
    backdrop-filter: saturate(1.4) blur(12px);
  }

  .nav-item {
    display: flex;
    flex-direction: column;
    align-items: center;
    gap: 0.2rem;
    padding: 0.55rem 0.25rem;
    font-size: 0.72rem;
    font-weight: 600;
    color: var(--color-muted);
    text-align: center;
    text-decoration: none;
    border-radius: 14px;
    transition:
      background 0.15s,
      color 0.15s;
  }

  .nav-item:hover {
    color: var(--color-text);
    background: rgb(27 36 49 / 0.05);
  }

  .nav-icon {
    font-size: 1.35rem;
    line-height: 1.2;
    filter: grayscale(1);
    opacity: 0.7;
  }

  .nav-item.active {
    color: var(--color-primary);
    background: var(--color-primary-soft);
  }

  .nav-item.active .nav-icon {
    filter: none;
    opacity: 1;
  }

  .create {
    color: var(--color-primary);
  }

  .create-icon {
    display: grid;
    place-items: center;
    width: 2.4rem;
    height: 2.4rem;
    font-size: 1.5rem;
    line-height: 1;
    color: #fff;
    background: linear-gradient(140deg, #2a6b5f 0%, #1a4f4a 100%);
    border-radius: 50%;
    box-shadow: 0 8px 18px -8px rgb(31 92 86 / 0.7);
  }
}
</style>
