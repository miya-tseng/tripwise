import type { ChecklistItem, ChecklistSection } from '@/types/checklist'
import { countDays } from '@/utils/date'
import { t } from '@/i18n'
import { monthDayLabel } from '@/utils/overview'

export interface SectionMeta {
  value: ChecklistSection
  icon: string
}

export const SECTIONS: SectionMeta[] = [
  { value: 'ToBook', icon: '🎟️' },
  { value: 'ToPack', icon: '🧳' },
  { value: 'Other', icon: '📝' },
]

export function sectionLabel(section: ChecklistSection): string {
  return t(`checklist.sections.${section}.label`)
}

export function sectionPlaceholder(section: ChecklistSection): string {
  return t(`checklist.sections.${section}.placeholder`)
}

const PACKING_SUGGESTION_KEYS = [
  'passport',
  'phoneCharger',
  'powerAdapter',
  'medicine',
  'toiletries',
  'cashAndCards',
  'umbrella',
  'comfortableShoes',
] as const

export function packingSuggestions(): string[] {
  return PACKING_SUGGESTION_KEYS.map((key) => t(`checklist.suggestions.${key}`))
}

export function itemsIn(items: ChecklistItem[], section: ChecklistSection): ChecklistItem[] {
  return items.filter((item) => item.section === section).sort((a, b) => a.position - b.position)
}

export function isOverdue(item: Pick<ChecklistItem, 'done' | 'dueDate'>, today: string): boolean {
  return !item.done && item.dueDate !== null && item.dueDate < today
}

export function dueLabel(dueDate: string, today: string): string {
  const days = countDays(today, dueDate) - 1
  const date = monthDayLabel(dueDate)

  if (days < 0) {
    return t('checklist.due.overdue', { date })
  }

  if (days === 0) {
    return t('checklist.due.today')
  }

  if (days === 1) {
    return t('checklist.due.tomorrow')
  }

  return days < 7 ? t('checklist.due.inDays', { n: days }) : t('checklist.due.on', { date })
}

export function missingSuggestions(items: ChecklistItem[], limit = 6): string[] {
  const existing = new Set(items.map((item) => item.text.trim().toLowerCase()))
  return packingSuggestions()
    .filter((text) => !existing.has(text.toLowerCase()))
    .slice(0, limit)
}

export function moveId(ids: string[], id: string, toIndex: number): string[] {
  const from = ids.indexOf(id)

  if (from < 0) {
    return ids
  }

  const result = ids.filter((other) => other !== id)
  const clamped = Math.min(Math.max(toIndex, 0), result.length)
  result.splice(clamped, 0, id)
  return result
}

export function progressPercent(done: number, total: number): number {
  return total > 0 ? Math.round((done / total) * 100) : 0
}
