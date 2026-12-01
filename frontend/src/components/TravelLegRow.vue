<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { TRAVEL_MODES, type TravelLeg, type TravelMode } from '@/types/travel'
import { formatDuration, legSummary, TRAVEL_ICONS } from '@/utils/travel'

const props = defineProps<{
  leg: TravelLeg | null
  toName: string
  fromName: string
  directionsUrl: string
}>()

const emit = defineEmits<{
  mode: [mode: TravelMode]
}>()

const { t } = useI18n()

const mode = computed(() => props.leg?.mode ?? 'Transit')

function onModeChange(event: Event) {
  emit('mode', (event.target as HTMLSelectElement).value as TravelMode)
}
</script>

<template>
  <div class="travel" :class="{ tight: leg?.notEnoughTime }" data-testid="travel-leg">
    <template v-if="leg">
      <label class="mode">
        <span class="visually-hidden">{{ t('schedule.travel.modeLabel', { name: toName }) }}</span>
        <select :value="mode" data-testid="travel-mode" @change="onModeChange">
          <option v-for="option in TRAVEL_MODES" :key="option" :value="option">
            {{ TRAVEL_ICONS[option] }} {{ t(`schedule.travel.modes.${option}`) }}
          </option>
        </select>
      </label>
      <span v-if="leg.found" class="summary" data-testid="travel-summary">{{
        legSummary(leg)
      }}</span>
      <span v-else class="summary muted" data-testid="travel-summary">{{
        t('schedule.travel.notFound')
      }}</span>
      <span
        v-if="leg.notEnoughTime"
        class="warning"
        role="status"
        :title="t('schedule.travel.gap', { gap: formatDuration(leg.gapMinutes) })"
        data-testid="travel-warning"
      >
        ⚠️ {{ t('schedule.travel.notEnoughTime') }}
      </span>
    </template>
    <a
      class="directions-link"
      :href="directionsUrl"
      target="_blank"
      rel="noopener noreferrer"
      data-testid="directions-link"
    >
      <span class="directions-full">{{
        t('schedule.days.directionsFrom', { name: fromName })
      }}</span>
      <span class="directions-short">{{ t('schedule.days.directions') }}</span> ↗
    </a>
  </div>
</template>

<style scoped>
.travel {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.35rem 0.6rem;
  color: var(--color-muted);
}

.mode select {
  min-height: 1.75rem;
  padding: 0.1rem 0.4rem;
  font: inherit;
  font-size: 0.76rem;
  font-weight: 600;
  color: var(--color-text);
  background: var(--color-surface);
  border: 1px solid var(--color-border);
  border-radius: 999px;
  cursor: pointer;
}

.summary {
  font-weight: 600;
  color: var(--color-text);
}

.summary.muted {
  color: var(--color-muted);
  font-weight: 500;
}

.warning {
  padding: 0.1rem 0.5rem;
  font-size: 0.74rem;
  font-weight: 700;
  color: #9a3412;
  background: #ffedd5;
  border-radius: 999px;
}

.tight .summary {
  color: #9a3412;
}

.directions-link {
  color: var(--color-primary);
  font-weight: 600;
  text-decoration: none;
}

.directions-link:hover {
  text-decoration: underline;
}

.directions-short {
  display: none;
}

.visually-hidden {
  position: absolute;
  width: 1px;
  height: 1px;
  overflow: hidden;
  clip-path: inset(50%);
  white-space: nowrap;
}

@media (max-width: 560px) {
  .directions-full {
    display: none;
  }

  .directions-short {
    display: inline;
  }
}
</style>
