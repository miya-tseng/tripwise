import { afterEach, describe, expect, it } from 'vitest'
import { ApiError } from '@/api/http'
import { i18n } from '@/i18n'
import { errorMessage } from '../errors'
import { newSessionToken } from '../sessionToken'

describe('errorMessage', () => {
  afterEach(() => {
    i18n.global.locale.value = 'en'
  })

  it('uses the message of an error and a fallback otherwise', () => {
    expect(errorMessage(new Error('Trip not found.'))).toBe('Trip not found.')
    expect(errorMessage('boom')).toBe('Something went wrong.')
    expect(errorMessage(null, 'Place search failed.')).toBe('Place search failed.')
  })

  it('translates a known error code with its arguments', () => {
    const error = new ApiError(
      'The activity overlaps with "Senso-ji" (10:00-11:00) on 2021-05-01.',
      409,
      'activityOverlap',
      { name: 'Senso-ji', start: '10:00', end: '11:00', date: '2021-05-01' },
    )

    expect(errorMessage(error)).toBe(error.message)

    i18n.global.locale.value = 'zh-TW'

    expect(errorMessage(error)).toBe('這個時段和「Senso-ji」（2021-05-01 10:00–11:00）重疊了。')
  })

  it('follows the current language each time the message is shown', () => {
    const error = new ApiError('Place not found.', 400, 'placeNotFound')

    i18n.global.locale.value = 'zh-TW'
    expect(errorMessage(error)).toBe('找不到這個地點。')

    i18n.global.locale.value = 'en'
    expect(errorMessage(error)).toBe('Place not found.')
  })

  it.each([
    [1, '1 activity falls outside the new dates. Move or delete it first.'],
    [2, '2 activities fall outside the new dates. Move or delete them first.'],
  ])('builds the English message for %i activities like the server', (count, message) => {
    const error = new ApiError(message, 409, 'tripDatesConflict', { count })

    expect(errorMessage(error)).toBe(message)
  })

  it('keeps the validation messages of the server in English and summarises them in Chinese', () => {
    const error = new ApiError('The Name field is required.', 400, 'validationFailed')

    expect(errorMessage(error)).toBe('The Name field is required.')

    i18n.global.locale.value = 'zh-TW'

    expect(errorMessage(error)).toBe('有些欄位填寫不正確，請檢查後再試一次。')
  })

  it('falls back to the server detail for an unknown or missing code', () => {
    i18n.global.locale.value = 'zh-TW'

    expect(errorMessage(new ApiError('Something new broke.', 400, 'somethingNew'))).toBe(
      'Something new broke.',
    )
    expect(errorMessage(new ApiError('No code here.', 400))).toBe('No code here.')
  })
})

describe('newSessionToken', () => {
  it('creates a different token each time', () => {
    expect(newSessionToken()).not.toBe(newSessionToken())
  })
})
