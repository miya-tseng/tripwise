<script setup lang="ts">
import { computed, useId } from 'vue'
import { useI18n } from 'vue-i18n'
import BaseDialog from '@/components/BaseDialog.vue'
import type { BestRoute } from '@/types/travel'
import { formatTime } from '@/utils/schedule'
import { formatDuration } from '@/utils/travel'

const props = withDefaults(
  defineProps<{
    open: boolean
    dayNumber: number
    route: BestRoute | null
    loading?: boolean
    applying?: boolean
    error?: string | null
  }>(),
  {
    loading: false,
    applying: false,
    error: null,
  },
)

const emit = defineEmits<{
  apply: []
  close: []
}>()

const { t } = useI18n()
const titleId = useId()

const shorter = computed(() => props.route?.outcome === 'Shorter')

const notice = computed(() => {
  switch (props.route?.outcome) {
    case 'AlreadyBest':
      return t('schedule.bestRoute.alreadyBest')
    case 'TooFewPlaces':
      return t('schedule.bestRoute.tooFewPlaces')
    case 'DoesNotFit':
      return t('schedule.bestRoute.doesNotFit')
    default:
      return null
  }
})
</script>

<template>
  <BaseDialog
    :open="open"
    :labelledby="titleId"
    width="440px"
    testid="best-route-dialog"
    @close="emit('close')"
  >
    <h2 :id="titleId" class="title">{{ t('schedule.bestRoute.title', { n: dayNumber }) }}</h2>

    <p v-if="loading" class="status" role="status" data-testid="best-route-loading">
      {{ t('schedule.bestRoute.loading') }}
    </p>

    <template v-else-if="route">
      <p v-if="notice" class="status" data-testid="best-route-notice">{{ notice }}</p>

      <template v-if="shorter">
        <p class="saving" data-testid="best-route-saving">
          {{ t('schedule.bestRoute.saves', { minutes: formatDuration(route.savedMinutes) }) }}
        </p>
        <p class="travel">
          {{
            t('schedule.bestRoute.travel', {
              before: formatDuration(route.currentTravelMinutes),
              after: formatDuration(route.proposedTravelMinutes),
            })
          }}
        </p>
        <ol class="stops">
          <li
            v-for="activity in route.activities"
            :key="activity.activityId"
            class="stop"
            :class="{ moved: activity.moved, fixed: activity.fixed }"
            data-testid="best-route-stop"
          >
            <span class="time">
              {{ formatTime(activity.startTime) }} – {{ formatTime(activity.endTime) }}
            </span>
            <span class="name">{{ activity.name }}</span>
            <span
              v-if="activity.fixed"
              class="tag"
              :title="t('schedule.bestRoute.fixed')"
              :aria-label="t('schedule.bestRoute.fixed')"
              >🔒</span
            >
            <span v-else-if="activity.moved" class="tag moved-tag">{{
              t('schedule.bestRoute.moved')
            }}</span>
          </li>
        </ol>
      </template>
    </template>

    <p v-if="error" class="error" role="alert" data-testid="best-route-error">{{ error }}</p>

    <div class="actions">
      <button
        type="button"
        class="btn btn-secondary"
        data-testid="best-route-close"
        @click="emit('close')"
      >
        {{ t('schedule.bestRoute.close') }}
      </button>
      <button
        v-if="shorter"
        type="button"
        class="btn btn-primary"
        :disabled="applying"
        data-testid="best-route-apply"
        @click="emit('apply')"
      >
        {{ t('schedule.bestRoute.apply') }}
      </button>
    </div>
  </BaseDialog>
</template>

<style scoped>
.title {
  font-family: var(--font-display);
  font-size: 1.3rem;
  font-weight: 700;
}

.status {
  margin-top: 0.75rem;
  color: var(--color-muted);
}

.saving {
  margin-top: 0.75rem;
  font-size: 1.05rem;
  font-weight: 700;
  color: var(--color-primary);
}

.travel {
  margin-top: 0.15rem;
  font-size: 0.85rem;
  color: var(--color-muted);
}

.stops {
  display: grid;
  gap: 0.35rem;
  margin: 1rem 0 0;
  padding: 0;
  list-style: none;
  counter-reset: stop;
}

.stop {
  display: grid;
  grid-template-columns: auto minmax(0, 1fr) auto;
  align-items: center;
  gap: 0.6rem;
  padding: 0.5rem 0.7rem;
  background: var(--color-surface);
  border: 1px solid var(--color-border);
  border-radius: var(--radius-sm);
}

.stop.moved {
  border-color: var(--color-primary);
  background: var(--color-primary-soft);
}

.stop.fixed {
  opacity: 0.8;
}

.time {
  font-size: 0.82rem;
  font-variant-numeric: tabular-nums;
  color: var(--color-muted);
}

.name {
  font-weight: 600;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.tag {
  font-size: 0.75rem;
}

.moved-tag {
  font-weight: 700;
  color: var(--color-primary);
}

.error {
  margin-top: 0.75rem;
  color: var(--color-danger);
}

.actions {
  display: flex;
  justify-content: flex-end;
  gap: 0.6rem;
  margin-top: 1.25rem;
}
</style>
