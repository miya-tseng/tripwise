import type { PlannerMessage } from '@/types/planner'

export function recentHistory(messages: PlannerMessage[], limit: number): PlannerMessage[] {
  const recent = messages.slice(-limit)
  const firstUser = recent.findIndex((message) => message.role === 'User')
  return firstUser === -1 ? [] : recent.slice(firstUser)
}
