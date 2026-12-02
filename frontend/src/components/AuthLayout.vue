<script setup lang="ts">
import { useId } from 'vue'
import AppLogo from '@/components/AppLogo.vue'
import LanguageSwitch from '@/components/LanguageSwitch.vue'

defineProps<{ title: string; intro?: string; testid?: string }>()

const titleId = useId()
</script>

<template>
  <main class="auth-page">
    <div class="corner">
      <LanguageSwitch />
    </div>
    <section class="auth card" :aria-labelledby="titleId" :data-testid="testid">
      <div class="brand">
        <AppLogo :size="40" />
        <span class="wordmark">TripWise</span>
      </div>

      <slot name="before-heading" />

      <header class="heading">
        <h1 :id="titleId" class="display">{{ title }}</h1>
        <p v-if="intro" class="intro">{{ intro }}</p>
      </header>

      <slot />
    </section>
  </main>
</template>

<style scoped>
.auth-page {
  position: relative;
  min-height: 100vh;
  display: grid;
  place-items: center;
  padding: 4.5rem 1rem 2rem;
}

.corner {
  position: absolute;
  top: 1rem;
  right: clamp(1rem, 3vw, 2rem);
}

.auth {
  width: 100%;
  max-width: 420px;
  display: flex;
  flex-direction: column;
  gap: 1.1rem;
  padding: 2rem 1.75rem;
  box-shadow: var(--shadow-lg);
}

.brand {
  display: flex;
  align-items: center;
  gap: 0.6rem;
}

.wordmark {
  font-family: var(--font-display);
  font-size: 1.4rem;
  font-weight: 700;
  letter-spacing: -0.01em;
}

.heading h1 {
  font-size: 1.7rem;
  line-height: 1.15;
}

.intro {
  margin-top: 0.3rem;
  font-size: 0.92rem;
  color: var(--color-muted);
}
</style>
