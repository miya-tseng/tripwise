<script setup lang="ts">
import { computed, inject, onMounted, ref } from 'vue'
import { RouterLink, routerKey } from 'vue-router'
import { storeToRefs } from 'pinia'
import { useI18n } from 'vue-i18n'
import AuthLayout from '@/components/AuthLayout.vue'
import { useAuthStore } from '@/stores/auth'

const props = withDefaults(defineProps<{ user?: unknown; token?: unknown }>(), {
  user: undefined,
  token: undefined,
})

const { t } = useI18n()
const router = inject(routerKey, null)
const auth = useAuthStore()
const { submitting, error } = storeToRefs(auth)

const password = ref('')

const complete = computed(
  () =>
    typeof props.user === 'string' &&
    props.user.length > 0 &&
    typeof props.token === 'string' &&
    props.token.length > 0,
)

onMounted(() => auth.clearError())

async function submit() {
  if (submitting.value || !complete.value) {
    return
  }

  const done = await auth.resetPassword({
    userId: props.user as string,
    token: props.token as string,
    password: password.value,
  })

  if (done) {
    await router?.replace({ name: 'home' })
  }
}
</script>

<template>
  <AuthLayout
    :title="t('auth.reset.title')"
    :intro="complete ? t('auth.reset.intro') : undefined"
    testid="reset-password-page"
  >
    <div v-if="!complete" role="alert" class="alert" data-testid="reset-broken-link">
      {{ t('errors.invalidResetLink') }}
    </div>

    <form v-else class="form" data-testid="reset-form" @submit.prevent="submit">
      <label class="field">
        <span class="field-label">{{ t('auth.reset.newPassword') }}</span>
        <input
          v-model="password"
          class="text-input"
          name="password"
          type="password"
          autocomplete="new-password"
          required
          data-testid="reset-password"
        />
      </label>

      <div v-if="error" role="alert" class="alert" data-testid="reset-error">{{ error }}</div>

      <button
        type="submit"
        class="btn btn-primary"
        :disabled="submitting"
        data-testid="reset-submit"
      >
        {{ submitting ? t('auth.reset.saving') : t('auth.reset.save') }}
      </button>
    </form>

    <RouterLink
      :to="{ name: complete && !error ? 'login' : 'forgot-password' }"
      class="back"
      data-testid="reset-back"
    >
      {{ complete && !error ? t('auth.backToSignIn') : t('auth.reset.askAgain') }}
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
