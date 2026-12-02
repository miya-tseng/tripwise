<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { useTripAccess } from '@/composables/useTripAccess'
import { ref } from 'vue'
import type { Stay } from '@/types/stay'
import { bookingStatusMeta } from '@/utils/activityDetails'
import { formatCurrency } from '@/utils/money'
import { nightsLabel, stayRangeLabel } from '@/utils/stays'

defineProps<{
  stays: Stay[]
  nightsWithoutStay: number
}>()

const emit = defineEmits<{
  add: []
  edit: [stay: Stay]
}>()

const { t } = useI18n()
const { canEdit } = useTripAccess()

function edit(stay: Stay) {
  if (canEdit.value) {
    emit('edit', stay)
  }
}

const staysOpen = ref(false)
</script>

<template>
  <section class="stays" :aria-label="t('stay.summary.title')" data-testid="stays-section">
    <div class="stays-head">
      <h2 class="stays-title">{{ t('stay.summary.title') }}</h2>
      <button
        v-if="stays.length > 0"
        type="button"
        class="stays-toggle"
        :aria-expanded="staysOpen"
        data-testid="stays-toggle"
        @click="staysOpen = !staysOpen"
      >
        🛏 {{ t('stay.summary.count', stays.length) }}
        <span class="stays-toggle-hint">{{
          staysOpen ? t('stay.summary.hide') : t('stay.summary.show')
        }}</span>
      </button>
      <span v-if="nightsWithoutStay > 0" class="stays-hint" data-testid="nights-without-stay">
        {{ t('stay.summary.withoutStay', { nights: nightsLabel(nightsWithoutStay) }) }}
      </span>
      <button
        v-if="canEdit"
        type="button"
        class="btn btn-secondary btn-small add-stay"
        data-testid="add-stay"
        @click="emit('add')"
      >
        {{ t('stay.summary.add') }}
      </button>
    </div>
    <ul v-if="stays.length > 0" class="stay-cards" :class="{ collapsed: !staysOpen }">
      <li v-for="stay in stays" :key="stay.id">
        <component
          :is="canEdit ? 'button' : 'div'"
          :type="canEdit ? 'button' : undefined"
          class="stay-card"
          :class="{ readonly: !canEdit }"
          data-testid="stay-card"
          @click="edit(stay)"
        >
          <span class="stay-card-name" data-testid="stay-card-name">🛏 {{ stay.name }}</span>
          <span class="stay-card-dates">
            {{ stayRangeLabel(stay) }} · {{ nightsLabel(stay.nights) }}
          </span>
          <span class="stay-card-foot">
            <span v-if="stay.cost > 0" data-testid="stay-card-cost">{{
              formatCurrency(stay.cost, stay.currency)
            }}</span>
            <span
              v-if="stay.bookingStatus !== 'NotNeeded'"
              class="booking-badge"
              :class="`tone-${bookingStatusMeta(stay.bookingStatus).tone}`"
            >
              {{ bookingStatusMeta(stay.bookingStatus).label }}
            </span>
          </span>
        </component>
      </li>
    </ul>
  </section>
</template>

<style scoped>
.stays {
  margin-bottom: 1.25rem;
}

.stays-head {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  margin-bottom: 0.6rem;
}

.stays-title {
  font-size: 1rem;
  font-weight: 700;
}

.stays-hint {
  font-size: 0.82rem;
  color: var(--color-muted);
}

.stays-head .btn {
  margin-left: auto;
}

.stay-cards {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(230px, 1fr));
  gap: 0.6rem;
  padding: 0;
  list-style: none;
}

.stay-card {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  width: 100%;
  padding: 0.75rem 0.9rem;
  font: inherit;
  text-align: left;
  color: var(--color-text);
  background: var(--color-surface);
  border: 1px solid var(--color-border);
  border-radius: var(--radius-lg);
  cursor: pointer;
}

.stay-card:hover {
  border-color: var(--color-primary);
}

.stay-card.readonly {
  cursor: default;
}

.stay-card.readonly:hover {
  border-color: var(--color-border);
}

.stay-card-name {
  font-weight: 600;
  overflow-wrap: anywhere;
}

.stay-card-dates {
  font-size: 0.82rem;
  color: var(--color-muted);
}

.stay-card-foot {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  font-size: 0.85rem;
  font-variant-numeric: tabular-nums;
}

.stay-cards.collapsed {
  display: none;
}

.stays-title {
  display: none;
}

.stays-toggle {
  display: inline-flex;
  align-items: center;
  gap: 0.5rem;
  align-self: flex-start;
  padding: 0.45rem 0.8rem;
  font: inherit;
  font-size: 0.85rem;
  font-weight: 600;
  color: var(--color-text);
  background: var(--color-surface);
  border: 1px solid var(--color-border);
  border-radius: 999px;
  cursor: pointer;
}

.stays-toggle-hint {
  font-size: 0.78rem;
  color: var(--color-primary);
}

@media (max-width: 720px) {
  .add-stay {
    display: none;
  }

  .stays {
    margin-bottom: 0.9rem;
  }
}
</style>
