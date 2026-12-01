import { beforeEach, describe, expect, it, vi } from 'vitest'
import { nextTick, ref } from 'vue'
import { fetchTravel, setArrivalMode } from '@/api/travel'
import { ApiError } from '@/api/http'
import type { ScheduleDay } from '@/types/activity'
import type { TravelLeg } from '@/types/travel'
import { useTravel } from '../useTravel'

vi.mock('@/api/travel')

const leg: TravelLeg = {
  fromActivityId: 'temple',
  toActivityId: 'tower',
  date: '2026-12-01',
  mode: 'Transit',
  modeChosen: false,
  found: true,
  distanceMeters: 1783,
  durationMinutes: 12,
  transfers: 0,
  gapMinutes: 30,
  notEnoughTime: false,
}

const flush = () => new Promise((resolve) => setTimeout(resolve))

describe('useTravel', () => {
  beforeEach(() => {
    vi.resetAllMocks()
    vi.mocked(fetchTravel).mockResolvedValue([leg])
    vi.mocked(setArrivalMode).mockResolvedValue()
  })

  it('loads the legs of the trip by the activity they lead to', async () => {
    const travel = useTravel(ref('trip-1'), ref<ScheduleDay[]>([]))
    await flush()

    expect(fetchTravel).toHaveBeenCalledWith('trip-1')
    expect(travel.legsByActivity.value).toEqual({ tower: leg })
  })

  it('reloads when the plan changes', async () => {
    const days = ref<ScheduleDay[]>([])
    useTravel(ref('trip-1'), days)
    await flush()

    days.value = [{ date: '2026-12-01', activities: [] }]
    await nextTick()
    await flush()

    expect(fetchTravel).toHaveBeenCalledTimes(2)
  })

  it('saves a chosen mode and goes back to the default with null', async () => {
    const travel = useTravel(ref('trip-1'), ref<ScheduleDay[]>([]))
    await flush()

    await travel.chooseMode('tower', 'Walk')
    await travel.chooseMode('tower', 'Transit')

    expect(setArrivalMode).toHaveBeenNthCalledWith(1, 'trip-1', 'tower', 'Walk')
    expect(setArrivalMode).toHaveBeenNthCalledWith(2, 'trip-1', 'tower', null)
  })

  it('keeps the page working when travel cannot be loaded', async () => {
    vi.mocked(fetchTravel).mockRejectedValue(new ApiError('down', 502))
    const travel = useTravel(ref('trip-1'), ref<ScheduleDay[]>([]))
    await flush()

    expect(travel.legs.value).toEqual([])
  })

  it('reports a mode that could not be saved', async () => {
    vi.mocked(setArrivalMode).mockRejectedValue(new ApiError('Activity not found', 404))
    const travel = useTravel(ref('trip-1'), ref<ScheduleDay[]>([]))

    await travel.chooseMode('tower', 'Walk')

    expect(travel.error.value).toBe('Activity not found')
  })
})
