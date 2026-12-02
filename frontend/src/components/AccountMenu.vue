<script setup lang="ts">
import { computed, ref } from 'vue'
import { storeToRefs } from 'pinia'
import { useI18n } from 'vue-i18n'
import { useClickOutside } from '@/composables/useClickOutside'
import { useAuthStore } from '@/stores/auth'
import { loadPage } from '@/utils/navigation'

withDefaults(defineProps<{ placement?: 'side' | 'bar' }>(), { placement: 'bar' })

const { t } = useI18n()
const auth = useAuthStore()
const { user } = storeToRefs(auth)

const root = ref<HTMLElement | null>(null)
const open = ref(false)
const signingOut = ref(false)

const initial = computed(() => user.value?.name.trim().charAt(0).toUpperCase() || '?')

useClickOutside(root, open, () => (open.value = false))

async function signOut() {
  signingOut.value = true
  await auth.logout()
  open.value = false
  signingOut.value = false
  loadPage('/login')
}
</script>

<template>
  <div v-if="user" ref="root" class="account" :class="placement" @keydown.esc="open = false">
    <button
      type="button"
      class="account-button"
      aria-haspopup="menu"
      :aria-expanded="open"
      :aria-label="t('auth.accountOf', { name: user.name })"
      :title="user.name"
      data-testid="account-menu"
      @click="open = !open"
    >
      <span class="avatar" aria-hidden="true">{{ initial }}</span>
      <span class="account-name" data-testid="account-name">{{ user.name }}</span>
    </button>
    <div v-if="open" class="popover-menu account-panel" role="menu">
      <div class="who">
        <span class="who-name">{{ user.name }}</span>
        <span class="who-email" data-testid="account-email">{{ user.email }}</span>
      </div>
      <button
        type="button"
        class="menu-item"
        role="menuitem"
        :disabled="signingOut"
        data-testid="sign-out"
        @click="signOut"
      >
        {{ t('auth.signOut') }}
      </button>
    </div>
  </div>
</template>

<style scoped>
.account {
  position: relative;
  flex-shrink: 0;
}

.account-button {
  display: inline-flex;
  align-items: center;
  gap: 0.45rem;
  padding: 0.2rem;
  font: inherit;
  color: var(--color-muted);
  background: none;
  border: 0;
  border-radius: 999px;
  cursor: pointer;
  transition:
    background-color 0.15s,
    color 0.15s;
}

.account-button:hover,
.account-button[aria-expanded='true'] {
  color: var(--color-text);
  background: rgb(27 36 49 / 0.06);
}

.account-button:focus-visible {
  outline: 2px solid var(--color-primary-ring);
  outline-offset: 2px;
}

.avatar {
  display: grid;
  place-items: center;
  width: 2rem;
  height: 2rem;
  font-size: 0.85rem;
  font-weight: 700;
  color: var(--color-primary);
  background: var(--color-primary-soft);
  border: 1px solid rgb(31 92 86 / 0.18);
  border-radius: 50%;
}

.bar .account-name {
  display: none;
}

.side {
  align-self: stretch;
}

.side .account-button {
  width: 100%;
  flex-direction: column;
  gap: 0.15rem;
  padding: 0.45rem 0.25rem;
  border-radius: 14px;
}

.side .account-name {
  max-width: 100%;
  overflow: hidden;
  font-size: 0.7rem;
  font-weight: 600;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.account-panel {
  position: absolute;
  z-index: 70;
  min-width: 13rem;
  padding: 0.3rem;
}

.bar .account-panel {
  top: calc(100% + 0.35rem);
  right: 0;
}

.side .account-panel {
  bottom: 0;
  left: calc(100% + 0.5rem);
}

.who {
  display: flex;
  flex-direction: column;
  gap: 0.05rem;
  padding: 0.55rem 0.75rem 0.6rem;
  margin-bottom: 0.25rem;
  border-bottom: 1px solid var(--color-border);
}

.who-name {
  font-weight: 700;
}

.who-email {
  overflow: hidden;
  font-size: 0.8rem;
  color: var(--color-muted);
  text-overflow: ellipsis;
  white-space: nowrap;
}

.menu-item {
  width: 100%;
  padding: 0.55rem 0.75rem;
  font: inherit;
  font-size: 0.92rem;
  text-align: left;
  color: var(--color-text);
  background: none;
  border: 0;
  border-radius: 8px;
  cursor: pointer;
}

.menu-item:hover,
.menu-item:focus-visible {
  background: var(--color-primary-soft);
  outline: none;
}
</style>
