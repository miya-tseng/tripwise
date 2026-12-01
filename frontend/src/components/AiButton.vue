<script setup lang="ts">
import { useI18n } from 'vue-i18n'

withDefaults(defineProps<{ open?: boolean }>(), { open: false })

const emit = defineEmits<{ toggle: [] }>()

const { t } = useI18n()
</script>

<template>
  <button
    type="button"
    class="ai-button"
    :class="{ active: open }"
    :aria-label="open ? t('planner.button.close') : t('planner.button.open')"
    :aria-expanded="open"
    :title="open ? t('planner.button.close') : t('planner.button.open')"
    data-testid="plan-with-ai"
    @click="emit('toggle')"
  >
    <span class="ai-icon" aria-hidden="true">{{ open ? '✕' : '✨' }}</span>
    <span class="ai-label">{{
      open ? t('planner.button.closeShort') : t('planner.button.open')
    }}</span>
  </button>
</template>

<style scoped>
.ai-button {
  display: inline-flex;
  align-items: center;
  gap: 0.45rem;
  height: 3.25rem;
  padding: 0 1.3rem 0 1.1rem;
  font: inherit;
  font-size: 0.98rem;
  font-weight: 700;
  color: #fff;
  background: linear-gradient(135deg, #d9844f 0%, #b85a3c 55%, #8f3f5e 100%);
  border: 0;
  border-radius: 999px;
  box-shadow: 0 12px 28px -10px rgb(160 70 60 / 0.75);
  cursor: pointer;
  transition:
    transform 0.15s ease,
    box-shadow 0.15s ease;
}

.ai-button:hover {
  transform: translateY(-2px);
  box-shadow: 0 16px 32px -10px rgb(160 70 60 / 0.85);
}

.ai-button:focus-visible {
  outline: 3px solid var(--color-primary-ring, rgb(31 92 86 / 0.35));
  outline-offset: 3px;
}

.ai-icon {
  font-size: 1.2rem;
  line-height: 1;
}

@media (max-width: 720px) {
  .ai-button {
    justify-content: center;
    width: 3.5rem;
    height: 3.5rem;
    padding: 0;
    border-radius: 50%;
  }

  .ai-label {
    display: none;
  }

  .ai-icon {
    font-size: 1.45rem;
  }
}
</style>
