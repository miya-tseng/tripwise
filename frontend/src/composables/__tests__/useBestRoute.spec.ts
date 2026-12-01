import { beforeEach, describe, expect, it, vi } from 'vitest'
import { ref } from 'vue'
import { proposeBestRoute, setDayTimes } from '@/api/travel'
import { ApiError } from '@/api/http'
import type { Activity, ScheduleDay } from '@/types/activity'
import type { BestRoute } from '@/types/travel'
import { useBestRoute } from '../useBestRoute'

vi.mock('@/api/travel')

const route: BestRoute = {
  date: '2026-12-01',
  outcome: 'Shorter',
  currentTravelMinutes: 60,
  proposedTravelMinutes: 40,
  savedMinutes: 20,
  activities: [
    {
      activityId: 'b',
      name: 'B',
      startTime: '09:00:00',
      endTime: '10:00:00',
      fixed: false,
      moved: true,
    },
    {
      activityId: 'a',
      name: 'A',
      startTime: '10:20:00',
      endTime: '11:20:00',
      fixed: false,
      moved: true,
    },
  ],
}

const days: ScheduleDay[] = [
  {
    date: '2026-12-01',
    activities: [
      { id: 'a', startTime: '09:00:00' } as Activity,
      { id: 'b', startTime: '10:30:00' } as Activity,
    ],
  },
]

describe('useBestRoute', () => {
  const onChanged = vi.fn<() => Promise<void>>(async () => undefined)

  beforeEach(() => {
    vi.resetAllMocks()
    vi.mocked(proposeBestRoute).mockResolvedValue(route)
    vi.mocked(setDayTimes).mockResolvedValue()
  })

  function setUp() {
    return useBestRoute(ref('trip-1'), ref(days), onChanged)
  }

  it('asks for the best route of a day without changing anything', async () => {
    const bestRoute = setUp()

    await bestRoute.show('2026-12-01', 1)

    expect(proposeBestRoute).toHaveBeenCalledWith('trip-1', '2026-12-01')
    expect(bestRoute.open.value).toBe(true)
    expect(bestRoute.route.value).toEqual(route)
    expect(setDayTimes).not.toHaveBeenCalled()
  })

  it('applies the new times and remembers the old ones to undo', async () => {
    const bestRoute = setUp()
    await bestRoute.show('2026-12-01', 1)

    await bestRoute.apply()

    expect(setDayTimes).toHaveBeenCalledWith('trip-1', '2026-12-01', [
      { activityId: 'b', startTime: '09:00:00' },
      { activityId: 'a', startTime: '10:20:00' },
    ])
    expect(bestRoute.open.value).toBe(false)
    expect(bestRoute.applied.value?.dayNumber).toBe(1)
    expect(onChanged).toHaveBeenCalledTimes(1)

    await bestRoute.undo()

    expect(setDayTimes).toHaveBeenLastCalledWith('trip-1', '2026-12-01', [
      { activityId: 'a', startTime: '09:00:00' },
      { activityId: 'b', startTime: '10:30:00' },
    ])
    expect(bestRoute.applied.value).toBeNull()
    expect(bestRoute.undone.value).toBe(1)
  })

  it('keeps the dialog open with the error when applying fails', async () => {
    vi.mocked(setDayTimes).mockRejectedValue(new ApiError('Activity overlap', 409))
    const bestRoute = setUp()
    await bestRoute.show('2026-12-01', 1)

    await bestRoute.apply()

    expect(bestRoute.open.value).toBe(true)
    expect(bestRoute.error.value).toBe('Activity overlap')
    expect(bestRoute.applied.value).toBeNull()
  })

  it('shows an error when the route cannot be found', async () => {
    vi.mocked(proposeBestRoute).mockRejectedValue(new ApiError('Trip not found', 404))
    const bestRoute = setUp()

    await bestRoute.show('2026-12-01', 1)

    expect(bestRoute.error.value).toBe('Trip not found')
    expect(bestRoute.loading.value).toBe(false)
  })
})
