<script setup lang="ts">
import { computed, onMounted, ref, useId } from 'vue'
import { useI18n } from 'vue-i18n'
import BaseDialog from '@/components/BaseDialog.vue'
import PlaceSearch from '@/components/PlaceSearch.vue'
import { fetchAlternativeCenter, fetchAlternatives } from '@/api/alternatives'
import { useScheduleStore } from '@/stores/schedule'
import type { Activity } from '@/types/activity'
import { ALTERNATIVE_REASONS, type Alternative, type AlternativeReason } from '@/types/alternative'
import type { GeoPoint, PlaceSuggestion } from '@/types/place'
import { newSessionToken } from '@/utils/sessionToken'
import { placeLink } from '@/utils/mapsLinks'
import { formatTime } from '@/utils/schedule'
import { formatDistance } from '@/utils/travel'

const props = defineProps<{
  activity: Activity
}>()

const emit = defineEmits<{
  close: []
}>()

const { t, locale } = useI18n()
const store = useScheduleStore()

const titleId = useId()
const reason = ref<AlternativeReason | null>(null)
const alternatives = ref<Alternative[]>([])
const loading = ref(false)
const error = ref<string | null>(null)
const choosingId = ref<string | null>(null)
let latestRequest = 0

const searchInputId = useId()
const sessionToken = newSessionToken()
const searched = ref<PlaceSuggestion | null>(null)
const center = ref<GeoPoint | null>(null)
const searchNear = computed<GeoPoint | null>(() => {
  const place = props.activity.place ?? null
  return place
    ? { latitude: place.latitude, longitude: place.longitude }
    : (center.value ?? destinationPoint())
})

function destinationPoint(): GeoPoint | null {
  const destination = store.trip?.destination
  return destination ? { latitude: destination.latitude, longitude: destination.longitude } : null
}

onMounted(async () => {
  const tripId = store.trip?.id

  if (!tripId || props.activity.place) {
    return
  }

  try {
    center.value = await fetchAlternativeCenter(tripId, props.activity.id)
  } catch {
    center.value = null
  }
})

const startTime = computed(() => formatTime(props.activity.startTime))

async function chooseReason(chosen: AlternativeReason) {
  const tripId = store.trip?.id

  if (!tripId) {
    return
  }

  const requestId = ++latestRequest
  reason.value = chosen
  alternatives.value = []
  error.value = null
  loading.value = true

  try {
    const result = await fetchAlternatives(tripId, props.activity.id, chosen)
    if (requestId === latestRequest) {
      alternatives.value = result
    }
  } catch {
    if (requestId === latestRequest) {
      error.value = t('activity.alternatives.error')
    }
  } finally {
    if (requestId === latestRequest) {
      loading.value = false
    }
  }
}

async function choose(alternative: Alternative) {
  await replaceWith(alternative.place.placeId)
}

async function chooseSearched() {
  if (searched.value) {
    await replaceWith(searched.value.placeId)
  }
}

async function replaceWith(placeId: string) {
  choosingId.value = placeId
  error.value = null

  try {
    await store.replacePlace(props.activity.id, placeId)
    emit('close')
  } catch {
    error.value = t('activity.alternatives.chooseError')
  } finally {
    choosingId.value = null
  }
}

function close() {
  latestRequest++
  emit('close')
}

function formatRating(alternative: Alternative): string | null {
  if (alternative.rating === null) {
    return null
  }

  const rating = alternative.rating.toFixed(1)

  return alternative.ratingCount === null
    ? t('activity.alternatives.ratingOnly', { rating })
    : t('activity.alternatives.rating', {
        rating,
        count: new Intl.NumberFormat(locale.value).format(alternative.ratingCount),
      })
}
</script>

<template>
  <BaseDialog
    :open="true"
    variant="sheet"
    width="520px"
    :labelledby="titleId"
    testid="alternatives-dialog"
    @close="close"
  >
    <header class="header">
      <div>
        <span class="eyebrow">{{ t('activity.alternatives.eyebrow') }}</span>
        <h2 :id="titleId" class="section-title">
          {{ t('activity.alternatives.title', { name: activity.name }) }}
        </h2>
      </div>
      <button
        type="button"
        class="btn btn-ghost btn-small"
        :aria-label="t('activity.alternatives.close')"
        data-testid="close-alternatives"
        @click="close"
      >
        ✕
      </button>
    </header>

    <div class="body">
      <p class="question">{{ t('activity.alternatives.question') }}</p>
      <div class="reasons" role="group" :aria-label="t('activity.alternatives.question')">
        <button
          v-for="option in ALTERNATIVE_REASONS"
          :key="option"
          type="button"
          class="reason"
          :class="{ selected: reason === option }"
          :aria-pressed="reason === option"
          :data-testid="`alternative-reason-${option.toLowerCase()}`"
          @click="chooseReason(option)"
        >
          {{ t(`activity.alternatives.reasons.${option}`) }}
        </button>
      </div>

      <template v-if="reason">
        <p v-if="loading" class="message" data-testid="alternatives-loading">
          <span class="spinner" aria-hidden="true" />
          {{ t('activity.alternatives.loading', { name: activity.name }) }}
        </p>
        <p v-else-if="error" class="message error" role="alert" data-testid="alternatives-error">
          {{ error }}
        </p>
        <p v-else-if="alternatives.length === 0" class="message" data-testid="alternatives-empty">
          {{ t('activity.alternatives.empty') }}
        </p>
        <ul v-else class="alternative-list" aria-live="polite">
          <li
            v-for="alternative in alternatives"
            :key="alternative.place.placeId"
            class="alternative"
            data-testid="alternative"
          >
            <div class="alternative-main">
              <span class="alternative-name" data-testid="alternative-name">
                {{ alternative.place.name }}
              </span>
              <span class="alternative-address">{{ alternative.place.address }}</span>
              <span class="alternative-meta">
                <span class="chip" data-testid="alternative-distance">
                  {{ formatDistance(alternative.distanceMeters) }}
                </span>
                <span
                  v-if="formatRating(alternative)"
                  class="chip rating"
                  data-testid="alternative-rating"
                >
                  {{ formatRating(alternative) }}
                </span>
                <span
                  v-if="alternative.openAtActivityTime !== null"
                  class="chip"
                  :class="alternative.openAtActivityTime ? 'open' : 'closed'"
                  data-testid="alternative-hours"
                >
                  {{
                    alternative.openAtActivityTime
                      ? t('activity.alternatives.openAt', { time: startTime })
                      : t('activity.alternatives.maybeClosedAt', { time: startTime })
                  }}
                </span>
                <a
                  :href="placeLink(alternative.place)"
                  target="_blank"
                  rel="noopener noreferrer"
                  class="maps-link"
                  data-testid="alternative-map-link"
                >
                  {{ t('activity.alternatives.mapLink') }}
                </a>
              </span>
            </div>
            <button
              type="button"
              class="btn btn-secondary btn-small"
              data-testid="choose-alternative"
              :disabled="choosingId !== null"
              @click="choose(alternative)"
            >
              {{
                choosingId === alternative.place.placeId
                  ? t('activity.alternatives.choosing')
                  : t('activity.alternatives.choose')
              }}
            </button>
          </li>
        </ul>
      </template>

      <section class="own-search" data-testid="alternative-search">
        <label class="question" :for="searchInputId">{{
          t('activity.alternatives.searchLabel')
        }}</label>
        <div class="own-search-row">
          <PlaceSearch
            v-model="searched"
            class="own-search-input"
            :session-token="sessionToken"
            :near="searchNear"
            :input-id="searchInputId"
            :placeholder="t('activity.alternatives.searchPlaceholder')"
          />
          <button
            v-if="searched"
            type="button"
            class="btn btn-primary btn-small"
            :disabled="choosingId !== null"
            data-testid="choose-searched-place"
            @click="chooseSearched"
          >
            {{
              choosingId === searched.placeId
                ? t('activity.alternatives.choosing')
                : t('activity.alternatives.choose')
            }}
          </button>
        </div>
        <p
          v-if="error && !reason"
          class="message error"
          role="alert"
          data-testid="alternative-search-error"
        >
          {{ error }}
        </p>
      </section>
    </div>

    <footer class="footer">
      <p class="note">{{ t('activity.alternatives.keepNote') }}</p>
      <button type="button" class="btn btn-ghost" data-testid="cancel-alternatives" @click="close">
        {{ t('ui.cancel') }}
      </button>
    </footer>
  </BaseDialog>
</template>

<style scoped>
.header {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 0.5rem;
  padding: 1.4rem 1.4rem 0;
}

.header .section-title {
  margin-top: 0.2rem;
  overflow-wrap: anywhere;
}

.body {
  flex: 1;
  min-width: 0;
  min-height: 0;
  overflow-y: auto;
  padding: 1rem 1.4rem;
}

.own-search {
  display: grid;
  gap: 0.5rem;
  margin-top: 1.25rem;
  padding-top: 1rem;
  border-top: 1px dashed var(--color-border);
}

.own-search-row {
  display: flex;
  align-items: flex-start;
  gap: 0.5rem;
}

.own-search-input {
  flex: 1;
  min-width: 0;
}

.question {
  font-size: 0.9rem;
  font-weight: 600;
  color: var(--color-muted);
}

.reasons {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem;
  margin-top: 0.6rem;
}

.reason {
  padding: 0.45rem 0.9rem;
  font: inherit;
  font-size: 0.88rem;
  font-weight: 600;
  color: var(--color-text);
  cursor: pointer;
  background: var(--color-surface-muted);
  border: 1px solid var(--color-border);
  border-radius: 999px;
  transition:
    background-color 0.15s,
    border-color 0.15s;
}

.reason:hover {
  border-color: var(--color-primary);
}

.reason.selected {
  color: var(--color-primary);
  background: var(--color-primary-soft);
  border-color: var(--color-primary);
}

.message {
  display: flex;
  align-items: center;
  gap: 0.6rem;
  margin-top: 1rem;
  font-size: 0.9rem;
  color: var(--color-muted);
}

.message.error {
  color: var(--color-danger);
}

.spinner {
  flex-shrink: 0;
  width: 1rem;
  height: 1rem;
  border: 2px solid var(--color-primary-soft);
  border-top-color: var(--color-primary);
  border-radius: 50%;
  animation: spin 0.7s linear infinite;
}

@keyframes spin {
  to {
    transform: rotate(360deg);
  }
}

.alternative-list {
  display: flex;
  flex-direction: column;
  gap: 0.6rem;
  margin: 1rem 0 0;
  padding: 0;
  list-style: none;
}

.alternative {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  min-width: 0;
  padding: 0.85rem 0.9rem;
  background: var(--color-surface-muted);
  border: 1px solid var(--color-border);
  border-radius: var(--radius-sm);
}

.alternative-main {
  flex: 1;
  display: flex;
  flex-direction: column;
  gap: 0.15rem;
  min-width: 0;
}

.alternative-name {
  font-weight: 700;
  overflow-wrap: anywhere;
}

.alternative-address {
  overflow: hidden;
  font-size: 0.78rem;
  color: var(--color-subtle);
  text-overflow: ellipsis;
  white-space: nowrap;
}

.alternative-meta {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.4rem 0.6rem;
  margin-top: 0.35rem;
}

.chip.open {
  color: var(--color-primary);
}

.chip.closed {
  color: var(--color-danger);
}

.maps-link {
  font-size: 0.78rem;
  font-weight: 600;
  color: var(--color-primary);
  text-decoration: none;
}

.maps-link:hover {
  text-decoration: underline;
}

.footer {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.75rem;
  padding: 0.9rem 1.4rem 1.2rem;
  border-top: 1px solid var(--color-border);
}

.note {
  font-size: 0.75rem;
  color: var(--color-subtle);
}

@media (max-width: 560px) {
  .alternative {
    flex-direction: column;
    align-items: stretch;
  }

  .alternative-main {
    width: 100%;
  }
}
</style>
