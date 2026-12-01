import { computed, ref, watch, type Ref } from 'vue'
import { fetchTravel, setArrivalMode } from '@/api/travel'
import type { ScheduleDay } from '@/types/activity'
import { DEFAULT_TRAVEL_MODE, type TravelLeg, type TravelMode } from '@/types/travel'
import { errorMessage } from '@/utils/errors'
import { legsByDestination, returnLegsByDate } from '@/utils/travel'

export function useTravel(tripId: Ref<string | null>, days: Ref<ScheduleDay[]>) {
  const legs = ref<TravelLeg[]>([])
  const error = ref<string | null>(null)
  let request = 0

  async function load(): Promise<void> {
    const id = tripId.value
    const current = ++request

    if (!id) {
      legs.value = []
      return
    }

    try {
      const loaded = await fetchTravel(id)

      if (current === request) {
        legs.value = loaded
      }
    } catch {
      if (current === request) {
        legs.value = []
      }
    }
  }

  async function chooseMode(activityId: string, mode: TravelMode): Promise<void> {
    const id = tripId.value

    if (!id) {
      return
    }

    error.value = null

    try {
      await setArrivalMode(id, activityId, mode === DEFAULT_TRAVEL_MODE ? null : mode)
      await load()
    } catch (e) {
      error.value = errorMessage(e)
    }
  }

  watch([tripId, days], load, { immediate: true })

  return {
    legs,
    legsByActivity: computed(() => legsByDestination(legs.value)),
    returnLegs: computed(() => returnLegsByDate(legs.value)),
    error,
    chooseMode,
    reload: load,
  }
}
