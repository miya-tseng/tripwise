<script setup lang="ts">
import { ref } from 'vue'
import { RouterLink } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { requestPasswordReset } from '@/api/auth'
import AuthLayout from '@/components/AuthLayout.vue'
import { errorMessage } from '@/utils/errors'

const { t, locale } = useI18n()

const email = ref('')
const sending = ref(false)
const sent = ref(false)
const error = ref<string | null>(null)

async function submit() {
  if (sending.value) {
    return
  }

  sending.value = true
  error.value = null

  try {
    await requestPasswordReset(email.value.trim(), locale.value)
    sent.value = true
  } catch (e) {
    error.value = errorMessage(e)
  } finally {
    sending.value = false
  }
}
</script>

<template>
  <AuthLayout
    :title="sent ? t('auth.forgot.sentTitle') : t('auth.forgot.title')"
    :intro="sent ? t('auth.forgot.sentIntro', { email: email.trim() }) : t('auth.forgot.intro')"
    testid="forgot-password-page"
  >
    <form v-if="!sent" class="form" data-testid="forgot-form" @submit.prevent="submit">
      <label class="field">
        <span class="field-label">{{ t('auth.email') }}</span>
        <input
          v-model="email"
          class="text-input"
          name="email"
          type="email"
          autocomplete="email"
          required
          data-testid="forgot-email"
        />
      </label>

      <div v-if="error" role="alert" class="alert" data-testid="forgot-error">{{ error }}</div>

      <button type="submit" class="btn btn-primary" :disabled="sending" data-testid="forgot-submit">
        {{ sending ? t('auth.forgot.sending') : t('auth.forgot.send') }}
      </button>
    </form>

    <RouterLink :to="{ name: 'login' }" class="back" data-testid="back-to-sign-in">
      {{ t('auth.backToSignIn') }}
    </RouterLink>
  </AuthLayout>
</template>

<style scoped>
.form {
  display: flex;
  flex-direction: column;
  gap: 0.9rem;
}

.back {
  align-self: center;
  font-size: 0.88rem;
  color: var(--color-primary);
}
</style>
