import type { PlannerMessage } from '@/types/planner'

const MAX_STORED_MESSAGES = 60

const conversationKey = (scope: string) => `tripwise.planner.${scope}`

function isMessage(value: unknown): value is PlannerMessage {
  const message = value as PlannerMessage
  return (
    typeof message === 'object' &&
    message !== null &&
    (message.role === 'User' || message.role === 'Assistant') &&
    typeof message.text === 'string'
  )
}

export function savedConversation(scope: string): PlannerMessage[] {
  try {
    const parsed: unknown = JSON.parse(localStorage.getItem(conversationKey(scope)) ?? '[]')
    return Array.isArray(parsed) ? parsed.filter(isMessage) : []
  } catch {
    return []
  }
}

export function saveConversation(scope: string, messages: PlannerMessage[]): void {
  try {
    if (messages.length === 0) {
      localStorage.removeItem(conversationKey(scope))
      return
    }

    localStorage.setItem(
      conversationKey(scope),
      JSON.stringify(messages.slice(-MAX_STORED_MESSAGES)),
    )
  } catch {
    return
  }
}

export function recentHistory(messages: PlannerMessage[], limit: number): PlannerMessage[] {
  const recent = messages.slice(-limit)
  const firstUser = recent.findIndex((message) => message.role === 'User')
  return firstUser === -1 ? [] : recent.slice(firstUser)
}
