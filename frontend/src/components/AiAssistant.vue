<script setup lang="ts">
import { computed, inject, ref, watch } from 'vue'
import { routerKey, useRoute } from 'vue-router'
import { fetchTrip } from '@/api/trips'
import AiButton from '@/components/AiButton.vue'
import PlannerPanel from '@/components/PlannerPanel.vue'
import { usePlannerStore } from '@/stores/planner'
import type { PlannerPage } from '@/types/planner'

const PAGES: Record<string, PlannerPage> = {
  home: 'Home',
  'all-trips': 'Trips',
  'trip-schedule': 'Itinerary',
  'trip-overview': 'Overview',
  'trip-checklist': 'Checklist',
}

const route = useRoute()
const router = inject(routerKey, null)
const planner = usePlannerStore()
const open = ref(false)
const tripStart = ref<string | null>(null)

const page = computed(() => PAGES[String(route.name)] ?? null)
const tripId = computed(() => (typeof route.params.id === 'string' ? route.params.id : null))
const raised = computed(() => route.name === 'trip-schedule')

watch(page, (value) => value && planner.setPage(value), { immediate: true })

watch(
  tripId,
  async (id) => {
    planner.open(id)
    tripStart.value = null

    if (id) {
      try {
        tripStart.value = (await fetchTrip(id)).startDate
      } catch {
        tripStart.value = null
      }
    }
  },
  { immediate: true },
)

async function apply() {
  const result = await planner.apply()

  if (result.createdTripId) {
    open.value = false
    router?.push({ name: 'trip-schedule', params: { id: result.createdTripId } })
  }
}
</script>

<template>
  <template v-if="page">
    <div class="ai-launcher" :class="{ raised }" data-testid="ai-launcher">
      <AiButton :open="open" @toggle="open = !open" />
    </div>

    <PlannerPanel
      :open="open"
      :trip-start="tripId ? (tripStart ?? '') : null"
      :proposed-trip="planner.trip"
      :messages="planner.messages"
      :changes="planner.changes"
      :sending="planner.sending"
      :applying="planner.applying"
      :error="planner.error"
      @close="open = false"
      @send="planner.send"
      @apply="apply"
      @discard="planner.discard"
      @start-over="planner.startOver"
      @dismiss-error="planner.clearError"
    />
  </template>
</template>

<style scoped>
.ai-launcher {
  position: fixed;
  right: 1.5rem;
  bottom: calc(1.5rem + env(safe-area-inset-bottom));
  z-index: 54;
}

@media (max-width: 720px) {
  .ai-launcher {
    right: 1rem;
    bottom: calc(5rem + env(safe-area-inset-bottom));
  }

  .ai-launcher.raised {
    bottom: calc(9.1rem + env(safe-area-inset-bottom));
  }
}
</style>
