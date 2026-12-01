<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import BaseDialog from '@/components/BaseDialog.vue'
import { computed, ref, useId, watch } from 'vue'
import ConfirmDialog from '@/components/ConfirmDialog.vue'
import ActivityForm, { type ActivityPrefill } from '@/components/ActivityForm.vue'
import type { Activity, SaveActivityInput } from '@/types/activity'
import type { ExchangeRates } from '@/types/currency'
import type { GeoPoint } from '@/types/place'
import { formatDayLabel } from '@/utils/date'

const props = withDefaults(
  defineProps<{
    open: boolean
    dates: string[]
    submit: (input: SaveActivityInput) => Promise<boolean>
    activity?: Activity | null
    prefill?: ActivityPrefill | null
    initialDate?: string | null
    rates?: ExchangeRates | null
    defaultCurrency?: string
    near?: GeoPoint | null
    error?: string | null
    formKey?: string
    remove?: (activityId: string) => Promise<boolean>
  }>(),
  {
    activity: null,
    prefill: null,
    initialDate: null,
    rates: null,
    defaultCurrency: 'TWD',
    near: null,
    error: null,
    formKey: 'activity',
    remove: undefined,
  },
)

const emit = defineEmits<{
  close: []
  dismissError: []
}>()

const { t } = useI18n()

const titleId = useId()
const confirmingDelete = ref(false)

watch(
  () => props.open,
  () => {
    confirmingDelete.value = false
  },
)

async function onConfirmDelete() {
  const activity = props.activity
  confirmingDelete.value = false

  if (activity && props.remove && (await props.remove(activity.id))) {
    emit('close')
  }
}

const title = computed(() =>
  props.activity
    ? t('activity.dialog.editTitle', { name: props.activity.name })
    : t('activity.dialog.addTitle'),
)
const subtitle = computed(() => {
  const date = props.activity?.date ?? props.prefill?.date ?? props.initialDate ?? props.dates[0]
  if (!date) {
    return ''
  }
  const dayNumber = props.dates.indexOf(date) + 1
  return dayNumber > 0
    ? `${t('schedule.dayNumber', { n: dayNumber })} · ${formatDayLabel(date)}`
    : formatDayLabel(date)
})

async function save(input: SaveActivityInput): Promise<boolean> {
  const saved = await props.submit(input)

  if (saved) {
    emit('close')
  }

  return saved
}
</script>

<template>
  <BaseDialog
    :open="open"
    variant="sheet"
    :labelledby="titleId"
    testid="activity-dialog"
    backdrop-testid="activity-dialog-backdrop"
    @close="emit('close')"
  >
    <header class="dialog-header">
      <div>
        <span class="eyebrow">{{
          activity ? t('activity.dialog.editing') : t('activity.dialog.plan')
        }}</span>
        <h2 :id="titleId" class="section-title">{{ title }}</h2>
        <p v-if="subtitle && !activity" class="subtitle">{{ subtitle }}</p>
      </div>
      <button
        type="button"
        class="btn btn-ghost btn-small close"
        :aria-label="t('schedule.actions.close')"
        data-testid="close-activity-dialog"
        @click="emit('close')"
      >
        ✕
      </button>
    </header>

    <div class="dialog-body">
      <ActivityForm
        :key="formKey"
        :dates="dates"
        :activity="activity"
        :prefill="prefill"
        :initial-date="initialDate"
        :submit="save"
        :rates="rates"
        :default-currency="defaultCurrency"
        :near="near"
        show-cancel
        @cancel="emit('close')"
      />
      <button
        v-if="activity && remove"
        type="button"
        class="btn btn-ghost btn-small delete-activity"
        data-testid="dialog-delete-activity"
        @click="confirmingDelete = true"
      >
        {{ t('activity.dialog.deleteThis') }}
      </button>
      <div v-if="error" role="alert" class="alert form-alert" data-testid="schedule-error">
        <span>{{ error }}</span>
        <button
          type="button"
          class="alert-close"
          :aria-label="t('schedule.actions.dismiss')"
          data-testid="dismiss-error"
          @click="emit('dismissError')"
        >
          ✕
        </button>
      </div>
    </div>
  </BaseDialog>

  <ConfirmDialog
    :open="confirmingDelete"
    :title="t('activity.dialog.deleteTitle')"
    :message="activity ? t('activity.dialog.deleteMessage', { name: activity.name }) : ''"
    :confirm-label="t('schedule.actions.delete')"
    @confirm="onConfirmDelete"
    @cancel="confirmingDelete = false"
  />
</template>

<style scoped>
.dialog-header {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 1rem;
  padding: 1.4rem 1.5rem 0.75rem;
}

.dialog-header .section-title {
  margin-top: 0.15rem;
  overflow-wrap: anywhere;
}

.subtitle {
  margin-top: 0.1rem;
  font-size: 0.85rem;
  color: var(--color-muted);
}

.dialog-body {
  padding: 0.25rem 1.5rem 1.5rem;
  overflow-y: auto;
}

.form-alert {
  margin-top: 1rem;
}

.delete-activity {
  align-self: flex-start;
  margin-top: 0.75rem;
  color: var(--color-danger);
}

.delete-activity:hover {
  background: var(--color-danger-soft);
}
</style>
