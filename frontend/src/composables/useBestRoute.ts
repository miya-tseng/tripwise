import { ref, type Ref } from 'vue'
import { proposeBestRoute, setDayTimes } from '@/api/travel'
import type { ScheduleDay } from '@/types/activity'
import type { ActivityStart, BestRoute } from '@/types/travel'
import { errorMessage } from '@/utils/errors'

interface AppliedRoute {
  date: string
  dayNumber: number
  previous: ActivityStart[]
}

export function useBestRoute(
  tripId: Ref<string | null>,
  days: Ref<ScheduleDay[]>,
  onChanged: () => Promise<void>,
) {
  const open = ref(false)
  const dayNumber = ref(1)
  const route = ref<BestRoute | null>(null)
  const loading = ref(false)
  const applying = ref(false)
  const error = ref<string | null>(null)
  const applied = ref<AppliedRoute | null>(null)
  const undone = ref<number | null>(null)
  let request = 0

  function startsOf(date: string): ActivityStart[] {
    const day = days.value.find((item) => item.date === date)
    return (day?.activities ?? []).map((activity) => ({
      activityId: activity.id,
      startTime: activity.startTime,
    }))
  }

  async function show(date: string, number: number): Promise<void> {
    const id = tripId.value

    if (!id) {
      return
    }

    const current = ++request
    open.value = true
    dayNumber.value = number
    route.value = null
    error.value = null
    loading.value = true

    try {
      const proposed = await proposeBestRoute(id, date)

      if (current === request) {
        route.value = proposed
      }
    } catch (e) {
      if (current === request) {
        error.value = errorMessage(e)
      }
    } finally {
      if (current === request) {
        loading.value = false
      }
    }
  }

  function close(): void {
    request++
    open.value = false
    loading.value = false
  }

  async function apply(): Promise<void> {
    const id = tripId.value
    const proposed = route.value

    if (!id || !proposed || applying.value) {
      return
    }

    const previous = startsOf(proposed.date)
    applying.value = true
    error.value = null

    try {
      await setDayTimes(
        id,
        proposed.date,
        proposed.activities.map((activity) => ({
          activityId: activity.activityId,
          startTime: activity.startTime,
        })),
      )
      applied.value = { date: proposed.date, dayNumber: dayNumber.value, previous }
      undone.value = null
      open.value = false
      await onChanged()
    } catch (e) {
      error.value = errorMessage(e)
    } finally {
      applying.value = false
    }
  }

  async function undo(): Promise<void> {
    const id = tripId.value
    const last = applied.value

    if (!id || !last) {
      return
    }

    error.value = null

    try {
      await setDayTimes(id, last.date, last.previous)
      applied.value = null
      undone.value = last.dayNumber
      await onChanged()
    } catch (e) {
      error.value = errorMessage(e)
    }
  }

  function dismiss(): void {
    applied.value = null
    undone.value = null
  }

  return {
    open,
    dayNumber,
    route,
    loading,
    applying,
    error,
    applied,
    undone,
    show,
    close,
    apply,
    undo,
    dismiss,
  }
}
