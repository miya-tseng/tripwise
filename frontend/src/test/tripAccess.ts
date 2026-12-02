import { ref } from 'vue'
import { tripAccessKey, tripAccessOf } from '@/composables/useTripAccess'
import type { TripRole } from '@/types/sharing'

export function provideAccess(role: TripRole | null, tripId: string | null = 'trip-1') {
  return { [tripAccessKey as symbol]: tripAccessOf(ref(tripId), ref(role)) }
}
