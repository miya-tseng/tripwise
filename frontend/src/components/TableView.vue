<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { computed, ref } from 'vue'
import type { Activity, ScheduleDay } from '@/types/activity'
import {
  DEFAULT_SORT,
  nextSort,
  tableGroups,
  type SortKey,
  type TableSort,
} from '@/utils/activityTable'
import { bookingStatusMeta, categoryMeta } from '@/utils/activityDetails'
import { formatDayLabel } from '@/utils/date'
import { formatCurrency, formatTwd } from '@/utils/money'
import { formatTime } from '@/utils/schedule'
import { useTripAccess } from '@/composables/useTripAccess'

const props = defineProps<{
  days: ScheduleDay[]
}>()

const emit = defineEmits<{
  edit: [activity: Activity]
}>()

const sort = ref<TableSort>(DEFAULT_SORT)

const groups = computed(() => tableGroups(props.days, sort.value))
const grouped = computed(() => sort.value.key === 'date')

const { t } = useI18n()
const { canEdit } = useTripAccess()

function edit(activity: Activity) {
  if (canEdit.value) {
    emit('edit', activity)
  }
}

const columns: { key: SortKey | null; id: SortKey | 'place' }[] = [
  { key: 'date', id: 'date' },
  { key: 'name', id: 'name' },
  { key: 'category', id: 'category' },
  { key: 'booking', id: 'booking' },
  { key: 'cost', id: 'cost' },
  { key: null, id: 'place' },
]

function ariaSort(key: SortKey | null): 'ascending' | 'descending' | undefined {
  if (key === null || sort.value.key !== key) {
    return undefined
  }

  return sort.value.direction === 'asc' ? 'ascending' : 'descending'
}

function sortBy(key: SortKey) {
  sort.value = nextSort(sort.value, key)
}

function subtotalText(total: number | null): string {
  return total === null ? '—' : formatTwd(total)
}

function isForeign(activity: Activity): boolean {
  return activity.cost > 0 && activity.currency !== 'TWD'
}
</script>

<template>
  <div class="table-wrap card" data-testid="table-view">
    <p v-if="groups.length === 0" class="empty" data-testid="table-empty">
      {{ t('schedule.table.empty') }}
    </p>
    <table v-else class="activity-table">
      <thead>
        <tr>
          <th
            v-for="column in columns"
            :key="column.id"
            scope="col"
            :aria-sort="ariaSort(column.key)"
            :class="{ numeric: column.key === 'cost' }"
          >
            <button
              v-if="column.key"
              type="button"
              class="sort-button"
              :data-testid="`sort-${column.key}`"
              @click="sortBy(column.key)"
            >
              {{ t(`schedule.table.columns.${column.id}`) }}
              <span class="sort-arrow" aria-hidden="true">{{
                sort.key === column.key ? (sort.direction === 'asc' ? '▲' : '▼') : ''
              }}</span>
            </button>
            <span v-else>{{ t(`schedule.table.columns.${column.id}`) }}</span>
          </th>
        </tr>
      </thead>
      <tbody v-for="group in groups" :key="group.date ?? 'all'">
        <tr v-if="grouped && group.date" class="group-row" data-testid="table-day">
          <th scope="rowgroup" colspan="4">
            {{
              t('schedule.table.group', {
                day: t('schedule.dayNumber', { n: group.dayNumber ?? 0 }),
                date: formatDayLabel(group.date),
              })
            }}
          </th>
          <td class="numeric subtotal" data-testid="table-day-total">
            {{ subtotalText(group.totalInTwd) }}
          </td>
          <td />
        </tr>
        <tr
          v-for="row in group.rows"
          :key="row.activity.id"
          class="activity-row"
          :class="{ readonly: !canEdit }"
          :tabindex="canEdit ? 0 : undefined"
          data-testid="table-row"
          @click="edit(row.activity)"
          @keydown.enter="edit(row.activity)"
        >
          <td class="when">
            <span v-if="!grouped" class="row-day">{{
              t('schedule.dayNumber', { n: row.dayNumber })
            }}</span>
            {{ formatTime(row.activity.startTime) }}–{{ formatTime(row.activity.endTime) }}
          </td>
          <td class="name" data-testid="table-name">{{ row.activity.name }}</td>
          <td>
            <span class="category">
              {{ categoryMeta(row.activity.category).icon }}
              {{ categoryMeta(row.activity.category).label }}
            </span>
          </td>
          <td>
            <span
              v-if="row.activity.bookingStatus !== 'NotNeeded'"
              class="booking-badge"
              :class="`tone-${bookingStatusMeta(row.activity.bookingStatus).tone}`"
            >
              {{ bookingStatusMeta(row.activity.bookingStatus).label }}
            </span>
          </td>
          <td class="numeric" data-testid="table-cost">
            <template v-if="row.activity.cost > 0">
              <span>{{ formatCurrency(row.activity.cost, row.activity.currency) }}</span>
              <span
                v-if="isForeign(row.activity) && row.activity.costInTwd !== null"
                class="converted"
              >
                ≈ {{ formatTwd(row.activity.costInTwd) }}
              </span>
            </template>
          </td>
          <td class="place">{{ row.activity.place?.name ?? '' }}</td>
        </tr>
        <tr v-if="!grouped" class="group-row total-row">
          <th scope="row" colspan="4">{{ t('schedule.table.total') }}</th>
          <td class="numeric subtotal" data-testid="table-total">
            {{ subtotalText(group.totalInTwd) }}
          </td>
          <td />
        </tr>
      </tbody>
    </table>
  </div>
</template>

<style scoped>
.table-wrap {
  overflow-x: auto;
  padding: 0;
}

.empty {
  padding: 2rem;
  text-align: center;
  color: var(--color-muted);
}

.activity-table {
  width: 100%;
  min-width: 760px;
  border-collapse: collapse;
  font-size: 0.9rem;
}

th,
td {
  padding: 0.6rem 0.9rem;
  text-align: left;
  vertical-align: middle;
  border-bottom: 1px solid var(--color-border);
}

thead th {
  position: sticky;
  top: 0;
  font-size: 0.75rem;
  font-weight: 700;
  letter-spacing: 0.06em;
  text-transform: uppercase;
  color: var(--color-muted);
  background: var(--color-surface);
}

.sort-button {
  display: inline-flex;
  align-items: center;
  gap: 0.3rem;
  padding: 0;
  font: inherit;
  letter-spacing: inherit;
  text-transform: inherit;
  color: inherit;
  background: none;
  border: 0;
  cursor: pointer;
}

.sort-button:hover,
th[aria-sort] .sort-button {
  color: var(--color-text);
}

.sort-arrow {
  min-width: 0.7rem;
  font-size: 0.6rem;
}

.numeric {
  text-align: right;
}

th.numeric .sort-button {
  flex-direction: row-reverse;
}

.group-row th,
.group-row td {
  padding-block: 0.5rem;
  font-weight: 700;
  color: var(--color-primary);
  background: var(--color-primary-soft);
}

.total-row th,
.total-row td {
  color: var(--color-text);
  background: var(--color-surface-muted);
}

.activity-row {
  cursor: pointer;
  transition: background 0.12s;
}

.activity-row:hover,
.activity-row:focus-visible {
  background: rgb(31 92 86 / 0.05);
  outline: none;
}

.activity-row.readonly {
  cursor: default;
}

.when {
  white-space: nowrap;
  color: var(--color-muted);
  font-variant-numeric: tabular-nums;
}

.row-day {
  margin-right: 0.35rem;
  font-weight: 700;
  color: var(--color-text);
}

.name {
  font-weight: 600;
}

.category {
  white-space: nowrap;
}

td.numeric {
  white-space: nowrap;
  font-variant-numeric: tabular-nums;
}

.converted {
  display: block;
  font-size: 0.78rem;
  color: var(--color-muted);
}

.place {
  color: var(--color-muted);
}
@media (max-width: 720px) {
  .activity-table,
  .activity-table thead,
  .activity-table tbody {
    display: block;
    width: 100%;
    min-width: 0;
  }

  .activity-table caption {
    display: none;
  }

  .activity-table thead tr {
    display: flex;
    gap: 0.25rem;
    overflow-x: auto;
    padding: 0.5rem 0.6rem;
    border-bottom: 1px solid var(--color-border);
  }

  .activity-table thead th {
    padding: 0;
    border: 0;
  }

  .activity-table thead th:last-child {
    display: none;
  }

  .activity-table thead th .sort-button {
    padding: 0.3rem 0.65rem;
    background: var(--color-surface-muted);
    border-radius: 999px;
  }

  .activity-table tbody tr {
    display: grid;
  }

  .group-row {
    grid-template-columns: 1fr auto;
    align-items: center;
  }

  .group-row td:empty {
    display: none;
  }

  .activity-row {
    grid-template-columns: minmax(0, 1fr) auto;
    grid-template-areas:
      'when cost'
      'name cost'
      'meta meta';
    padding: 0.55rem 0.9rem;
    border-bottom: 1px solid var(--color-border);
  }

  .activity-row td {
    padding: 0;
    border: 0;
  }

  .activity-row .when {
    grid-area: when;
    font-size: 0.78rem;
  }

  .activity-row .name {
    grid-area: name;
  }

  .activity-row td:nth-child(3),
  .activity-row td:nth-child(4) {
    grid-area: meta;
    display: inline-flex;
    font-size: 0.78rem;
    color: var(--color-muted);
  }

  .activity-row td:nth-child(4) {
    justify-self: end;
  }

  .activity-row td.numeric {
    grid-area: cost;
    align-self: center;
  }

  .activity-row .place {
    display: none;
  }

  .group-row th,
  .group-row td {
    border: 0;
  }
}
</style>
