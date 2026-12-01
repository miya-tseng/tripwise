import { computed, ref } from 'vue'
import { defineStore } from 'pinia'
import {
  applyPlan,
  createPlannedTrip,
  sendNewTripPlannerMessage,
  sendPlannerMessage,
} from '@/api/planner'
import type { PlanChange, PlannerMessage, PlannerPage, PlanTrip } from '@/types/planner'
import { errorMessage } from '@/utils/errors'
import { changesLabel } from '@/utils/planner'

const NEW_TRIP_SCOPE = 'new-trip'

export interface ApplyResult {
  applied: boolean
  createdTripId: string | null
}

export const usePlannerStore = defineStore('planner', () => {
  const scope = ref<string | null>(null)
  const messages = ref<PlannerMessage[]>([])
  const trip = ref<PlanTrip | null>(null)
  const changes = ref<PlanChange[]>([])
  const sending = ref(false)
  const applying = ref(false)
  const error = ref<string | null>(null)
  const page = ref<PlannerPage>('Home')
  const appliedCount = ref(0)

  const tripId = computed(() => (scope.value === NEW_TRIP_SCOPE ? null : scope.value))
  const isNewTrip = computed(() => scope.value === NEW_TRIP_SCOPE)
  const hasProposal = computed(() => changes.value.length > 0 || trip.value !== null)

  function open(id: string | null): void {
    const next = id ?? NEW_TRIP_SCOPE

    if (scope.value === next) {
      return
    }

    scope.value = next
    startOver()
  }

  function ask(message: string, history: PlannerMessage[]) {
    if (tripId.value) {
      return sendPlannerMessage(tripId.value, {
        message,
        history,
        page: page.value,
        changes: changes.value,
      })
    }

    return sendNewTripPlannerMessage({
      message,
      history,
      page: page.value,
      trip: trip.value,
      changes: changes.value,
    })
  }

  async function send(text: string): Promise<boolean> {
    const message = text.trim()

    if (!scope.value || message === '' || sending.value) {
      return false
    }

    const history = messages.value
    messages.value = [...history, { role: 'User', text: message }]
    sending.value = true
    error.value = null

    try {
      const reply = await ask(message, history)
      messages.value = [...messages.value, { role: 'Assistant', text: reply.message }]
      trip.value = isNewTrip.value ? reply.trip : null
      changes.value = reply.changes
      return true
    } catch (e) {
      messages.value = history
      error.value = errorMessage(e)
      return false
    } finally {
      sending.value = false
    }
  }

  async function apply(): Promise<ApplyResult> {
    const nothing: ApplyResult = { applied: false, createdTripId: null }

    if (!scope.value || !hasProposal.value || applying.value) {
      return nothing
    }

    applying.value = true
    error.value = null

    try {
      if (tripId.value) {
        await applyPlan(tripId.value, changes.value)
        say(`Applied ${changesLabel(changes.value.length)} to your trip.`)
        changes.value = []
        appliedCount.value++
        return { applied: true, createdTripId: null }
      }

      if (!trip.value) {
        return nothing
      }

      const created = await createPlannedTrip(trip.value, changes.value)
      startOver()
      return { applied: true, createdTripId: created.id }
    } catch (e) {
      error.value = errorMessage(e)
      return nothing
    } finally {
      applying.value = false
    }
  }

  function setPage(value: PlannerPage): void {
    page.value = value
  }

  function say(text: string): void {
    messages.value = [...messages.value, { role: 'Assistant', text }]
  }

  function discard(): void {
    changes.value = []
    trip.value = null
  }

  function startOver(): void {
    messages.value = []
    changes.value = []
    trip.value = null
    error.value = null
  }

  function clearError(): void {
    error.value = null
  }

  return {
    scope,
    tripId,
    isNewTrip,
    messages,
    trip,
    changes,
    sending,
    applying,
    error,
    hasProposal,
    page,
    appliedCount,
    setPage,
    open,
    send,
    apply,
    discard,
    startOver,
    clearError,
  }
})
