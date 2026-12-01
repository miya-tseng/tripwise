<script setup lang="ts">
import BaseDialog from '@/components/BaseDialog.vue'
import { computed, nextTick, ref, useId, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { newSessionToken } from '@/utils/sessionToken'
import { VueDatePicker } from '@vuepic/vue-datepicker'
import PlaceSearch from '@/components/PlaceSearch.vue'
import type { PlaceSuggestion } from '@/types/place'
import { MAX_TRIP_DAYS, type Trip, type UpdateTripInput } from '@/types/trip'
import { countDays, datePickerLanguage } from '@/utils/date'
import { daysLabel } from '@/utils/trips'

const props = withDefaults(
  defineProps<{
    open: boolean
    trip: Trip
    submit: (input: UpdateTripInput) => Promise<boolean>
    error?: string | null
  }>(),
  {
    error: null,
  },
)

const emit = defineEmits<{
  close: []
}>()

const { t } = useI18n()

const titleId = useId()
const destinationId = useId()
const nameInput = ref<HTMLInputElement | null>(null)

const datePickerRange = { partialRange: false, maxRange: MAX_TRIP_DAYS - 1 }
const datePickerTimeConfig = { enableTimePicker: false }
const datePickerInputAttrs = { name: 'edit-dates', clearable: false }

const name = ref('')
const destination = ref<PlaceSuggestion | null>(null)
const sessionToken = ref(newSessionToken())
const dates = ref<string[] | null>(null)
const submitting = ref(false)

const pickerLanguage = computed(() => datePickerLanguage())
const datePickerFormats = computed(() => ({ input: pickerLanguage.value.inputFormat }))

const startDate = computed(() => dates.value?.[0] ?? '')
const endDate = computed(() => dates.value?.[1] ?? '')
const datesHint = computed(() => {
  if (!startDate.value || !endDate.value) {
    return t('trips.upToDays', { n: MAX_TRIP_DAYS })
  }

  return daysLabel(countDays(startDate.value, endDate.value))
})
const canSubmit = computed(
  () => name.value.trim() !== '' && startDate.value !== '' && endDate.value !== '',
)

watch(
  () => props.open,
  async (open) => {
    if (open) {
      name.value = props.trip.name
      dates.value = [props.trip.startDate, props.trip.endDate]
      destination.value = props.trip.destination
        ? {
            placeId: props.trip.destination.placeId,
            name: props.trip.destination.name,
            description: props.trip.destination.address,
          }
        : null
      sessionToken.value = newSessionToken()
      await nextTick()
      nameInput.value?.focus()
    }
  },
  { immediate: true },
)

async function onSubmit() {
  if (!canSubmit.value || submitting.value) {
    return
  }

  submitting.value = true

  const saved = await props.submit({
    name: name.value,
    startDate: startDate.value,
    endDate: endDate.value,
    destinationPlaceId: destination.value?.placeId ?? null,
    ...(destination.value ? { placeSessionToken: sessionToken.value } : {}),
  })

  submitting.value = false

  if (saved) {
    emit('close')
  }
}
</script>

<template>
  <BaseDialog
    :open="open"
    tag="form"
    width="440px"
    :labelledby="titleId"
    testid="edit-trip-dialog"
    backdrop-testid="edit-trip-backdrop"
    @close="emit('close')"
    @submit="onSubmit"
  >
    <span class="eyebrow">{{ t('trips.dialog.tripDetails') }}</span>
    <h2 :id="titleId" class="title">{{ t('trips.dialog.editTrip') }}</h2>

    <label class="field">
      <span class="field-label">{{ t('trips.dialog.name') }}</span>
      <input
        ref="nameInput"
        v-model="name"
        class="text-input"
        name="edit-name"
        type="text"
        autocomplete="off"
        required
        maxlength="100"
      />
    </label>

    <div class="field">
      <label class="field-label" :for="destinationId">
        {{ t('trips.dialog.destination') }}
        <span class="field-hint">{{ t('ui.optional') }}</span>
      </label>
      <PlaceSearch
        v-model="destination"
        :session-token="sessionToken"
        :input-id="destinationId"
        kind="destination"
        :placeholder="t('trips.dialog.destinationPlaceholder')"
      />
    </div>

    <div class="field">
      <span class="field-label">
        {{ t('trips.dialog.dates') }}
        <span class="field-hint" data-testid="edit-dates-hint">{{ datesHint }}</span>
      </span>
      <VueDatePicker
        v-model="dates"
        :range="datePickerRange"
        auto-apply
        model-type="yyyy-MM-dd"
        :placeholder="pickerLanguage.placeholder"
        :formats="datePickerFormats"
        :locale="pickerLanguage.locale"
        :aria-labels="pickerLanguage.ariaLabels"
        :time-config="datePickerTimeConfig"
        :input-attrs="datePickerInputAttrs"
        teleport
      />
    </div>

    <div v-if="error" role="alert" class="alert" data-testid="edit-trip-error">
      {{ error }}
    </div>

    <div class="actions">
      <button
        type="button"
        class="btn btn-secondary"
        data-testid="cancel-edit-trip"
        @click="emit('close')"
      >
        {{ t('ui.cancel') }}
      </button>
      <button type="submit" class="btn btn-primary" :disabled="submitting || !canSubmit">
        {{ submitting ? t('ui.saving') : t('ui.save') }}
      </button>
    </div>
  </BaseDialog>
</template>

<style scoped>
.title {
  margin-top: -0.85rem;
  font-family: var(--font-display);
  font-size: 1.45rem;
  font-weight: 700;
}

.actions {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 0.75rem;
  margin-top: 0.25rem;
}
</style>
