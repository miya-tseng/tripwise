<script setup lang="ts">
import { computed, inject, onMounted, ref } from 'vue'
import { RouterLink, routerKey } from 'vue-router'
import { storeToRefs } from 'pinia'
import { useI18n } from 'vue-i18n'
import { fetchProviders, googleSignInUrl } from '@/api/auth'
import AuthLayout from '@/components/AuthLayout.vue'
import { useAuthStore } from '@/stores/auth'
import { loadPage, safeReturnUrl } from '@/utils/navigation'

type Mode = 'signIn' | 'register'

const props = withDefaults(defineProps<{ returnUrl?: unknown; failure?: unknown }>(), {
  returnUrl: undefined,
  failure: undefined,
})

const { t } = useI18n()
const router = inject(routerKey, null)
const auth = useAuthStore()
const { submitting, error } = storeToRefs(auth)

const mode = ref<Mode>('signIn')
const name = ref('')
const email = ref('')
const password = ref('')
const googleAvailable = ref(false)

const destination = computed(() => safeReturnUrl(props.returnUrl) ?? '/')
const googleFailed = computed(() => props.failure === 'google')
const registering = computed(() => mode.value === 'register')
const submitLabel = computed(() => {
  if (submitting.value) {
    return registering.value ? t('auth.registering') : t('auth.signingIn')
  }

  return registering.value ? t('auth.register') : t('auth.signIn')
})

onMounted(async () => {
  auth.clearError()

  try {
    googleAvailable.value = (await fetchProviders()).google
  } catch {
    googleAvailable.value = false
  }
})

function switchTo(next: Mode) {
  mode.value = next
  auth.clearError()
}

async function submit() {
  if (submitting.value) {
    return
  }

  const signedIn = registering.value
    ? await auth.register({
        name: name.value.trim(),
        email: email.value.trim(),
        password: password.value,
      })
    : await auth.login({ email: email.value.trim(), password: password.value })

  if (signedIn) {
    await router?.replace(destination.value)
  }
}

function signInWithGoogle() {
  loadPage(googleSignInUrl(destination.value))
}
</script>

<template>
  <AuthLayout
    :title="registering ? t('auth.registerTitle') : t('auth.signInTitle')"
    :intro="registering ? t('auth.registerIntro') : t('auth.signInIntro')"
    testid="login-page"
  >
    <template #before-heading>
      <div class="mode-toggle" role="group" :aria-label="t('auth.modes')">
        <button
          type="button"
          :aria-pressed="!registering"
          data-testid="auth-mode-sign-in"
          @click="switchTo('signIn')"
        >
          {{ t('auth.signIn') }}
        </button>
        <button
          type="button"
          :aria-pressed="registering"
          data-testid="auth-mode-register"
          @click="switchTo('register')"
        >
          {{ t('auth.register') }}
        </button>
      </div>
    </template>

    <div v-if="googleFailed && !error" role="alert" class="alert" data-testid="google-error">
      {{ t('auth.googleFailed') }}
    </div>

    <form class="form" data-testid="auth-form" @submit.prevent="submit">
      <label v-if="registering" class="field">
        <span class="field-label">{{ t('auth.name') }}</span>
        <input
          v-model="name"
          class="text-input"
          name="name"
          type="text"
          autocomplete="name"
          required
          maxlength="100"
          data-testid="auth-name"
        />
      </label>
      <label class="field">
        <span class="field-label">{{ t('auth.email') }}</span>
        <input
          v-model="email"
          class="text-input"
          name="email"
          type="email"
          autocomplete="email"
          required
          data-testid="auth-email"
        />
      </label>
      <label class="field">
        <span class="field-label">{{ t('auth.password') }}</span>
        <input
          v-model="password"
          class="text-input"
          name="password"
          type="password"
          :autocomplete="registering ? 'new-password' : 'current-password'"
          required
          data-testid="auth-password"
        />
      </label>
      <RouterLink
        v-if="!registering"
        :to="{ name: 'forgot-password' }"
        class="forgot"
        data-testid="forgot-password"
      >
        {{ t('auth.forgotLink') }}
      </RouterLink>

      <div v-if="error" role="alert" class="alert" data-testid="auth-error">
        {{ error }}
      </div>

      <button
        type="submit"
        class="btn btn-primary submit"
        :disabled="submitting"
        data-testid="auth-submit"
      >
        {{ submitLabel }}
      </button>
    </form>

    <template v-if="googleAvailable">
      <p class="divider" aria-hidden="true">
        <span>{{ t('auth.or') }}</span>
      </p>
      <button
        type="button"
        class="btn btn-secondary google"
        data-testid="google-sign-in"
        @click="signInWithGoogle"
      >
        <svg viewBox="0 0 24 24" aria-hidden="true">
          <path
            fill="#4285F4"
            d="M22.6 12.3c0-.8-.1-1.5-.2-2.2H12v4.2h5.9a5 5 0 0 1-2.2 3.3v2.7h3.6c2.1-1.9 3.3-4.8 3.3-8Z"
          />
          <path
            fill="#34A853"
            d="M12 23c3 0 5.5-1 7.3-2.7l-3.6-2.7c-1 .7-2.2 1.1-3.7 1.1-2.9 0-5.3-1.9-6.2-4.5H2.1v2.8A11 11 0 0 0 12 23Z"
          />
          <path fill="#FBBC05" d="M5.8 14.2a6.6 6.6 0 0 1 0-4.4V7H2.1a11 11 0 0 0 0 10l3.7-2.8Z" />
          <path
            fill="#EA4335"
            d="M12 5.4c1.6 0 3 .6 4.2 1.6l3.1-3.1A11 11 0 0 0 2.1 7l3.7 2.8C6.7 7.3 9.1 5.4 12 5.4Z"
          />
        </svg>
        {{ t('auth.google') }}
      </button>
    </template>
  </AuthLayout>
</template>

<style scoped>
.mode-toggle {
  display: grid;
  grid-template-columns: 1fr 1fr;
  padding: 0.2rem;
  background: rgb(27 36 49 / 0.06);
  border-radius: 10px;
}

.mode-toggle button {
  padding: 0.45rem 0.8rem;
  font: inherit;
  font-size: 0.88rem;
  font-weight: 600;
  color: var(--color-muted);
  background: none;
  border: none;
  border-radius: 8px;
  cursor: pointer;
}

.mode-toggle button[aria-pressed='true'] {
  color: var(--color-text);
  background: var(--color-surface);
  box-shadow: var(--shadow-sm);
}

.form {
  display: flex;
  flex-direction: column;
  gap: 0.9rem;
}

.forgot {
  align-self: flex-end;
  margin-top: -0.4rem;
  font-size: 0.85rem;
  color: var(--color-primary);
}

.submit {
  margin-top: 0.25rem;
}

.divider {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  font-size: 0.8rem;
  color: var(--color-subtle);
}

.divider::before,
.divider::after {
  content: '';
  flex: 1;
  height: 1px;
  background: var(--color-border);
}

.google svg {
  width: 1.1rem;
  height: 1.1rem;
}
</style>
