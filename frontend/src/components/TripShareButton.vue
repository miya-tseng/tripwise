<script setup lang="ts">
import { inject, ref } from 'vue'
import { routerKey } from 'vue-router'
import { useI18n } from 'vue-i18n'
import ShareTripDialog from '@/components/ShareTripDialog.vue'
import { useTripAccess } from '@/composables/useTripAccess'

defineProps<{ tripName: string }>()

const { t } = useI18n()
const router = inject(routerKey, null)
const { tripId, role, isOwner } = useTripAccess()
const open = ref(false)

function leaveTrip() {
  open.value = false
  void router?.push({ name: 'home' })
}
</script>

<template>
  <template v-if="tripId && role">
    <button
      type="button"
      class="btn btn-secondary btn-small share-button"
      :aria-label="isOwner ? t('sharing.share') : t('sharing.members')"
      :title="isOwner ? t('sharing.share') : t('sharing.members')"
      data-testid="share-trip"
      @click="open = true"
    >
      <svg viewBox="0 0 20 20" aria-hidden="true">
        <path
          v-if="isOwner"
          d="M10 12.5V3m0 0L6.5 6.5M10 3l3.5 3.5M5 9.5H4.5A1.5 1.5 0 0 0 3 11v4.5A1.5 1.5 0 0 0 4.5 17h11a1.5 1.5 0 0 0 1.5-1.5V11a1.5 1.5 0 0 0-1.5-1.5H15"
          fill="none"
          stroke="currentColor"
          stroke-width="1.6"
          stroke-linecap="round"
          stroke-linejoin="round"
        />
        <path
          v-else
          d="M7.5 9a2.75 2.75 0 1 0 0-5.5 2.75 2.75 0 0 0 0 5.5ZM2.5 16.5c0-2.5 2.2-4.5 5-4.5s5 2 5 4.5M13 4a2.5 2.5 0 0 1 0 5m2 3c1.5.5 2.5 2 2.5 4"
          fill="none"
          stroke="currentColor"
          stroke-width="1.6"
          stroke-linecap="round"
          stroke-linejoin="round"
        />
      </svg>
      <span class="share-label">{{ isOwner ? t('sharing.share') : t('sharing.members') }}</span>
    </button>
    <Teleport to="body">
      <ShareTripDialog
        :open="open"
        :trip-id="tripId"
        :trip-name="tripName"
        :role="role"
        @close="open = false"
        @left="leaveTrip"
      />
    </Teleport>
  </template>
</template>

<style scoped>
.share-button svg {
  width: 1rem;
  height: 1rem;
}

@media (max-width: 720px) {
  .share-button {
    width: 2.25rem;
    padding: 0;
  }

  .share-label {
    display: none;
  }
}
</style>
