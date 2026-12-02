<script setup lang="ts">
import { computed, inject, ref, useId, watch } from 'vue'
import { RouterLink, routerKey } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { acceptInvite, fetchInvitePreview } from '@/api/sharing'
import AppLogo from '@/components/AppLogo.vue'
import type { InvitePreview } from '@/types/sharing'
import { formatDateRange } from '@/utils/date'
import { errorMessage } from '@/utils/errors'

const props = defineProps<{ token: string }>()

const { t } = useI18n()
const router = inject(routerKey, null)
const titleId = useId()

const invite = ref<InvitePreview | null>(null)
const loading = ref(true)
const joining = ref(false)
const loadError = ref<string | null>(null)
const joinError = ref<string | null>(null)

const roleName = computed(() => (invite.value ? t(`sharing.roles.${invite.value.role}`) : ''))

watch(
  () => props.token,
  async (token) => {
    loading.value = true
    loadError.value = null
    invite.value = null

    try {
      invite.value = await fetchInvitePreview(token)
    } catch (e) {
      loadError.value = errorMessage(e)
    } finally {
      loading.value = false
    }
  },
  { immediate: true },
)

async function join() {
  if (joining.value) {
    return
  }

  joining.value = true
  joinError.value = null

  try {
    const accepted = await acceptInvite(props.token)
    await router?.replace({ name: 'trip-schedule', params: { id: accepted.tripId } })
  } catch (e) {
    joinError.value = errorMessage(e)
  } finally {
    joining.value = false
  }
}
</script>

<template>
  <main class="join-page">
    <section class="join card" :aria-labelledby="titleId" data-testid="join-page">
      <AppLogo :size="40" />

      <p v-if="loading" class="loading" aria-busy="true">{{ t('sharing.join.loading') }}</p>

      <template v-else-if="loadError">
        <h1 :id="titleId" class="display">{{ t('sharing.join.eyebrow') }}</h1>
        <div role="alert" class="alert" data-testid="join-error">{{ loadError }}</div>
        <RouterLink to="/" class="btn btn-secondary" data-testid="join-home">
          {{ t('sharing.join.home') }}
        </RouterLink>
      </template>

      <template v-else-if="invite">
        <div class="heading">
          <span class="eyebrow">{{ t('sharing.join.eyebrow') }}</span>
          <p class="invited">{{ t('sharing.join.title') }}</p>
          <h1 :id="titleId" class="display trip-name" data-testid="join-trip-name">
            {{ invite.tripName }}
          </h1>
          <p class="dates" data-testid="join-trip-dates">
            {{ formatDateRange(invite.startDate, invite.endDate) }}
          </p>
        </div>

        <div class="role" data-testid="join-role">
          <span class="chip">{{ roleName }}</span>
          <span class="role-text">
            <span class="role-title">{{ t('sharing.join.role', { role: roleName }) }}</span>
            <span class="role-hint">{{ t(`sharing.roleHints.${invite.role}`) }}</span>
          </span>
        </div>

        <div v-if="joinError" role="alert" class="alert" data-testid="join-error">
          {{ joinError }}
        </div>

        <button
          type="button"
          class="btn btn-primary"
          :disabled="joining"
          data-testid="join-trip"
          @click="join"
        >
          {{ joining ? t('sharing.join.joining') : t('sharing.join.button') }}
        </button>
      </template>
    </section>
  </main>
</template>

<style scoped>
.join-page {
  min-height: 100vh;
  display: grid;
  place-items: center;
  padding: 2rem 1rem;
}

.join {
  width: 100%;
  max-width: 420px;
  display: flex;
  flex-direction: column;
  align-items: stretch;
  gap: 1.1rem;
  padding: 2rem 1.75rem;
  text-align: center;
  box-shadow: var(--shadow-lg);
}

.join > :first-child {
  align-self: center;
}

.invited {
  margin-top: 0.4rem;
  color: var(--color-muted);
}

.trip-name {
  margin-top: 0.1rem;
  font-size: 1.8rem;
  line-height: 1.15;
  overflow-wrap: anywhere;
}

.dates {
  margin-top: 0.3rem;
  font-size: 0.92rem;
  color: var(--color-muted);
}

.role {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  padding: 0.8rem 0.9rem;
  text-align: left;
  background: var(--color-surface-muted);
  border: 1px solid var(--color-border);
  border-radius: var(--radius-sm);
}

.role-text {
  display: flex;
  flex-direction: column;
  min-width: 0;
}

.role-title {
  font-weight: 600;
}

.role-hint {
  font-size: 0.82rem;
  color: var(--color-muted);
}

.loading {
  color: var(--color-muted);
}
</style>
