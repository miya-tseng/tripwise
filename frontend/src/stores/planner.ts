import { computed, ref } from 'vue'
import { defineStore } from 'pinia'
import {
  applyPlan,
  createPlannedTrip,
  fetchConversation,
  saveConversation,
  sendNewTripPlannerMessage,
  sendPlannerMessage,
} from '@/api/planner'
import {
  MAX_PLANNER_HISTORY,
  type PlanChange,
  type PlannerMessage,
  type PlannerPage,
  type PlanTrip,
} from '@/types/planner'
import { errorMessage } from '@/utils/errors'
import { currentLocale, t } from '@/i18n'
import { changesLabel } from '@/utils/planner'
import { recentHistory } from '@/utils/plannerHistory'

const NEW_TRIP_SCOPE = 'new-trip'

interface Proposal {
  trip: PlanTrip | null
  changes: PlanChange[]
}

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

  const proposals = new Map<string, Proposal>()

  const tripIdOf = (value: string) => (value === NEW_TRIP_SCOPE ? null : value)

  function persist(target: string, value: PlannerMessage[]): Promise<void> {
    return saveConversation(tripIdOf(target), value).catch(() => undefined)
  }

  async function load(target: string): Promise<void> {
    try {
      const saved = await fetchConversation(tripIdOf(target))

      if (scope.value === target && messages.value.length === 0) {
        messages.value = saved
      }
    } catch {
      return
    }
  }

  function open(id: string | null): Promise<void> {
    const next = id ?? NEW_TRIP_SCOPE

    if (scope.value === next) {
      return Promise.resolve()
    }

    if (scope.value) {
      proposals.set(scope.value, { trip: trip.value, changes: changes.value })
    }

    const proposal = proposals.get(next)
    scope.value = next
    messages.value = []
    trip.value = proposal?.trip ?? null
    changes.value = proposal?.changes ?? []
    error.value = null
    return load(next)
  }

  function ask(message: string, conversation: PlannerMessage[]) {
    const history = recentHistory(conversation, MAX_PLANNER_HISTORY)

    if (tripId.value) {
      return sendPlannerMessage(tripId.value, {
        message,
        history,
        page: page.value,
        locale: currentLocale(),
        changes: changes.value,
      })
    }

    return sendNewTripPlannerMessage({
      message,
      history,
      page: page.value,
      locale: currentLocale(),
      trip: trip.value,
      changes: changes.value,
    })
  }

  async function send(text: string): Promise<boolean> {
    const message = text.trim()

    if (!scope.value || message === '' || sending.value) {
      return false
    }

    const target = scope.value
    const history = messages.value
    const asked: PlannerMessage[] = [...history, { role: 'User', text: message }]
    messages.value = asked
    sending.value = true
    error.value = null

    try {
      const reply = await ask(message, history)
      const answered: PlannerMessage[] = [...asked, { role: 'Assistant', text: reply.message }]
      void persist(target, answered)

      if (scope.value !== target) {
        return true
      }

      messages.value = answered
      trip.value = isNewTrip.value ? reply.trip : null
      changes.value = reply.changes
      return true
    } catch (e) {
      if (scope.value !== target) {
        return false
      }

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
        say(t('planner.applied', { changes: changesLabel(changes.value.length) }))
        changes.value = []
        appliedCount.value++
        return { applied: true, createdTripId: null }
      }

      if (!trip.value) {
        return nothing
      }

      const created = await createPlannedTrip(trip.value, changes.value)
      void persist(NEW_TRIP_SCOPE, [])
      proposals.delete(NEW_TRIP_SCOPE)
      scope.value = created.id
      trip.value = null
      changes.value = []
      say(t('planner.created', { name: created.name }))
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

    if (scope.value) {
      void persist(scope.value, messages.value)
    }
  }

  function discard(): void {
    changes.value = []
    trip.value = null
  }

  function startOver(): void {
    if (scope.value) {
      void persist(scope.value, [])
    }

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
