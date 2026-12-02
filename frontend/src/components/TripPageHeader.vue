<script setup lang="ts">
import { RouterLink } from 'vue-router'
import { useI18n } from 'vue-i18n'
import AccountMenu from '@/components/AccountMenu.vue'
import TripShareButton from '@/components/TripShareButton.vue'
import { useTripAccess } from '@/composables/useTripAccess'

defineProps<{
  name: string
  meta?: string
}>()

const { t } = useI18n()
const { canEdit } = useTripAccess()
</script>

<template>
  <header class="page-header" data-testid="trip-page-header">
    <div class="header-inner">
      <RouterLink to="/" class="back-link" :aria-label="t('nav.allTrips')" data-testid="back-link">
        <svg viewBox="0 0 20 20" aria-hidden="true">
          <path
            d="M16 10H5m4-4-4 4 4 4"
            fill="none"
            stroke="currentColor"
            stroke-width="1.7"
            stroke-linecap="round"
            stroke-linejoin="round"
          />
        </svg>
      </RouterLink>
      <div class="title">
        <p class="trip-name" data-testid="header-trip-name">{{ name }}</p>
        <p v-if="meta" class="trip-meta">{{ meta }}</p>
      </div>
      <span v-if="!canEdit" class="chip view-only" data-testid="view-only-badge">{{
        t('sharing.viewOnly')
      }}</span>
      <TripShareButton :trip-name="name" />
      <AccountMenu class="phone-account" />
    </div>
  </header>
</template>

<style scoped>
.page-header {
  position: sticky;
  top: 0;
  z-index: 30;
  background: rgb(246 243 237 / 0.88);
  border-bottom: 1px solid var(--color-border);
  backdrop-filter: saturate(1.4) blur(12px);
}

.header-inner {
  max-width: 1100px;
  margin: 0 auto;
  display: flex;
  align-items: center;
  gap: 0.85rem;
  padding: 0.7rem clamp(1rem, 3vw, 2rem);
}

.back-link {
  flex-shrink: 0;
  display: inline-grid;
  place-items: center;
  width: 2.25rem;
  height: 2.25rem;
  color: var(--color-muted);
  border-radius: 50%;
}

.back-link svg {
  width: 1.15rem;
  height: 1.15rem;
}

.back-link:hover {
  color: var(--color-primary);
  background: rgb(31 92 86 / 0.08);
}

.title {
  flex: 1;
  min-width: 0;
}

.trip-name {
  overflow: hidden;
  font-family: var(--font-display);
  font-size: 1.15rem;
  font-weight: 700;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.view-only {
  flex-shrink: 0;
  padding: 0.1rem 0.55rem;
  font-size: 0.7rem;
  color: var(--color-accent);
  background: var(--color-accent-soft);
}

.trip-meta {
  font-size: 0.8rem;
  color: var(--color-muted);
}
.phone-account {
  display: none;
}

@media (max-width: 720px) {
  .phone-account {
    display: block;
  }
}
</style>
