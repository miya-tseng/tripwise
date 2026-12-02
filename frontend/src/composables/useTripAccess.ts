import {
  computed,
  inject,
  provide,
  ref,
  watch,
  type ComputedRef,
  type InjectionKey,
  type Ref,
} from 'vue'
import { fetchTripAccess } from '@/api/sharing'
import type { TripRole } from '@/types/sharing'

export interface TripAccess {
  tripId: Readonly<Ref<string | null>>
  role: Readonly<Ref<TripRole | null>>
  canEdit: ComputedRef<boolean>
  isOwner: ComputedRef<boolean>
}

export const tripAccessKey: InjectionKey<TripAccess> = Symbol('tripAccess')

export function tripAccessOf(
  tripId: Readonly<Ref<string | null>>,
  role: Readonly<Ref<TripRole | null>>,
): TripAccess {
  return {
    tripId,
    role,
    canEdit: computed(() => role.value !== 'Viewer'),
    isOwner: computed(() => role.value === 'Owner'),
  }
}

export function provideTripAccess(tripId: Readonly<Ref<string | null>>): TripAccess {
  const role = ref<TripRole | null>(null)
  let latestRequest = 0

  watch(
    tripId,
    async (id) => {
      const request = ++latestRequest
      role.value = null

      if (!id) {
        return
      }

      try {
        const access = await fetchTripAccess(id)

        if (request === latestRequest) {
          role.value = access.role
        }
      } catch {
        if (request === latestRequest) {
          role.value = null
        }
      }
    },
    { immediate: true },
  )

  const access = tripAccessOf(tripId, role)
  provide(tripAccessKey, access)
  return access
}

export function useTripAccess(): TripAccess {
  return inject(tripAccessKey, () => tripAccessOf(ref(null), ref(null)), true)
}
