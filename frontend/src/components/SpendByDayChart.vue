<script setup lang="ts">
import { computed, ref } from 'vue'
import type { DaySpend } from '@/types/overview'
import { formatDayLabel } from '@/utils/date'
import { formatTwd } from '@/utils/money'
import { axisTicks, compactTwd, dayMax, monthDayLabel, percentOf } from '@/utils/overview'
import { useI18n } from 'vue-i18n'

const props = defineProps<{
  days: DaySpend[]
}>()

const emit = defineEmits<{
  openDay: [dayNumber: number]
}>()

const { t } = useI18n()

const hovered = ref<DaySpend | null>(null)

const max = computed(() => dayMax(props.days))
const ticks = computed(() => axisTicks(max.value).reverse())
const hasSpend = computed(() => max.value > 0)

function amountText(amount: number | null): string {
  return amount === null ? '—' : formatTwd(amount)
}

function label(day: DaySpend): string {
  return t('overview.byDay.barLabel', {
    n: day.dayNumber,
    date: formatDayLabel(day.date),
    amount: amountText(day.totalInTwd),
  })
}
</script>

<template>
  <div class="chart" data-testid="spend-by-day">
    <ul class="legend" :aria-label="t('overview.byDay.legend')">
      <li>
        <span class="swatch activities" aria-hidden="true" />{{ t('overview.byDay.activities') }}
      </li>
      <li><span class="swatch stays" aria-hidden="true" />{{ t('overview.byDay.stays') }}</li>
    </ul>

    <p v-if="!hasSpend" class="empty" data-testid="spend-by-day-empty">
      {{ t('overview.byDay.empty') }}
    </p>

    <div v-else class="plot">
      <div class="y-axis" aria-hidden="true">
        <span v-for="tick in ticks" :key="tick">{{ compactTwd(tick) }}</span>
      </div>
      <div class="area">
        <div class="gridlines" aria-hidden="true">
          <span v-for="tick in ticks" :key="tick" />
        </div>
        <div class="columns">
          <button
            v-for="day in days"
            :key="day.date"
            type="button"
            class="column"
            :class="{ active: hovered?.date === day.date }"
            :aria-label="label(day)"
            data-testid="day-bar"
            @mouseenter="hovered = day"
            @mouseleave="hovered = null"
            @focus="hovered = day"
            @blur="hovered = null"
            @click="emit('openDay', day.dayNumber)"
          >
            <span class="stack">
              <span
                v-if="day.stayInTwd"
                class="segment stays"
                :class="{ top: true }"
                :style="{ height: `${percentOf(day.stayInTwd, max)}%` }"
                data-testid="day-bar-stay"
              />
              <span
                v-if="day.activitiesInTwd"
                class="segment activities"
                :class="{ top: !day.stayInTwd }"
                :style="{ height: `${percentOf(day.activitiesInTwd, max)}%` }"
                data-testid="day-bar-activities"
              />
            </span>
            <span
              v-if="hovered?.date === day.date"
              class="tooltip"
              role="tooltip"
              data-testid="day-tooltip"
            >
              <strong>{{
                t('overview.byDay.tooltipTitle', {
                  n: day.dayNumber,
                  date: formatDayLabel(day.date),
                })
              }}</strong>
              <span class="tooltip-row">
                <span class="swatch activities" aria-hidden="true" />{{
                  t('overview.byDay.activities')
                }}
                <b>{{ amountText(day.activitiesInTwd) }}</b>
              </span>
              <span class="tooltip-row">
                <span class="swatch stays" aria-hidden="true" />{{ t('overview.byDay.stay') }}
                <b>{{ amountText(day.stayInTwd) }}</b>
              </span>
              <span class="tooltip-row total">
                {{ t('overview.byDay.total') }} <b>{{ amountText(day.totalInTwd) }}</b>
              </span>
            </span>
          </button>
        </div>
        <div class="x-axis" aria-hidden="true">
          <span v-for="day in days" :key="day.date">
            <b>{{ t('overview.byDay.axisDay', { n: day.dayNumber }) }}</b>
            <small>{{ monthDayLabel(day.date) }}</small>
          </span>
        </div>
      </div>
    </div>

    <table class="visually-hidden">
      <caption>
        {{
          t('overview.byDay.caption')
        }}
      </caption>
      <thead>
        <tr>
          <th scope="col">{{ t('overview.byDay.day') }}</th>
          <th scope="col">{{ t('overview.byDay.activities') }}</th>
          <th scope="col">{{ t('overview.byDay.stay') }}</th>
          <th scope="col">{{ t('overview.byDay.total') }}</th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="day in days" :key="day.date">
          <th scope="row">{{ t('overview.byDay.rowDay', { n: day.dayNumber }) }}</th>
          <td>{{ amountText(day.activitiesInTwd) }}</td>
          <td>{{ amountText(day.stayInTwd) }}</td>
          <td>{{ amountText(day.totalInTwd) }}</td>
        </tr>
      </tbody>
    </table>
  </div>
</template>

<style scoped>
.chart {
  --series-activities: #2a78d6;
  --series-stays: #eb6834;
  display: flex;
  flex-direction: column;
  gap: 0.9rem;
}

.legend {
  display: flex;
  gap: 1rem;
  margin: 0;
  padding: 0;
  list-style: none;
  font-size: 0.8rem;
  color: var(--color-muted);
}

.legend li {
  display: inline-flex;
  align-items: center;
  gap: 0.4rem;
}

.swatch {
  display: inline-block;
  width: 0.65rem;
  height: 0.65rem;
  border-radius: 3px;
}

.swatch.activities {
  background: var(--series-activities);
}

.swatch.stays {
  background: var(--series-stays);
}

.empty {
  padding: 2.5rem 1rem;
  font-size: 0.9rem;
  text-align: center;
  color: var(--color-muted);
}

.plot {
  display: grid;
  grid-template-columns: auto 1fr;
  gap: 0.6rem;
}

.y-axis {
  display: flex;
  flex-direction: column;
  justify-content: space-between;
  height: 13rem;
  font-size: 0.7rem;
  text-align: right;
  color: var(--color-subtle);
  font-variant-numeric: tabular-nums;
  transform: translateY(-0.4em);
}

.area {
  position: relative;
  min-width: 0;
}

.gridlines {
  position: absolute;
  inset: 0 0 auto;
  height: 13rem;
  display: flex;
  flex-direction: column;
  justify-content: space-between;
  pointer-events: none;
}

.gridlines span {
  border-top: 1px solid var(--color-border);
}

.gridlines span:last-child {
  border-top-color: var(--color-border-strong);
}

.columns {
  position: relative;
  display: flex;
  align-items: stretch;
  gap: 0.35rem;
  height: 13rem;
}

.column {
  position: relative;
  flex: 1;
  display: flex;
  align-items: flex-end;
  justify-content: center;
  min-width: 0;
  padding: 0;
  background: none;
  border: 0;
  border-radius: 6px;
  cursor: pointer;
}

.column.active,
.column:focus-visible {
  background: rgb(27 36 49 / 0.05);
  outline: none;
}

.stack {
  display: flex;
  flex-direction: column;
  justify-content: flex-end;
  gap: 2px;
  width: min(70%, 2.6rem);
  height: 100%;
}

.segment {
  display: block;
  min-height: 2px;
}

.segment.top {
  border-radius: 4px 4px 0 0;
}

.segment.activities {
  background: var(--series-activities);
}

.segment.stays {
  background: var(--series-stays);
}

.tooltip {
  position: absolute;
  bottom: calc(100% - 1.5rem);
  left: 50%;
  z-index: 5;
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  min-width: 11rem;
  padding: 0.6rem 0.75rem;
  font-size: 0.78rem;
  text-align: left;
  white-space: nowrap;
  color: var(--color-text);
  background: var(--color-surface);
  border: 1px solid var(--color-border);
  border-radius: 10px;
  box-shadow: var(--shadow-lg);
  transform: translateX(-50%);
  pointer-events: none;
}

.column:first-child .tooltip {
  left: 0;
  transform: none;
}

.column:last-child .tooltip {
  right: 0;
  left: auto;
  transform: none;
}

.tooltip-row {
  display: flex;
  align-items: center;
  gap: 0.4rem;
  color: var(--color-muted);
}

.tooltip-row b {
  margin-left: auto;
  padding-left: 1rem;
  color: var(--color-text);
  font-variant-numeric: tabular-nums;
}

.tooltip-row.total {
  padding-top: 0.25rem;
  border-top: 1px solid var(--color-border);
}

.x-axis {
  display: flex;
  gap: 0.35rem;
  margin-top: 0.45rem;
}

.x-axis span {
  flex: 1;
  display: flex;
  flex-direction: column;
  align-items: center;
  min-width: 0;
  font-size: 0.7rem;
  line-height: 1.2;
  color: var(--color-muted);
}

.x-axis b {
  color: var(--color-text);
}

.x-axis small {
  font-size: 0.65rem;
  white-space: nowrap;
}

.visually-hidden {
  position: absolute;
  width: 1px;
  height: 1px;
  overflow: hidden;
  clip-path: inset(50%);
  white-space: nowrap;
}
</style>
