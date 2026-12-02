<script setup lang="ts">
import { computed, nextTick, ref, useId, watch } from 'vue'
import {
  MAX_PLANNER_MESSAGE_LENGTH,
  type PlanChange,
  type PlannerMessage,
  type PlanTrip,
} from '@/types/planner'
import { changesLabel, planChangeView, planTripSummary, sortedChanges } from '@/utils/planner'
import { I18nT, useI18n } from 'vue-i18n'
import { useTripAccess } from '@/composables/useTripAccess'

const props = withDefaults(
  defineProps<{
    open: boolean
    tripStart?: string | null
    proposedTrip?: PlanTrip | null
    messages: PlannerMessage[]
    changes: PlanChange[]
    sending?: boolean
    applying?: boolean
    error?: string | null
  }>(),
  {
    tripStart: null,
    proposedTrip: null,
    sending: false,
    applying: false,
    error: null,
  },
)

const emit = defineEmits<{
  close: []
  send: [text: string]
  apply: []
  discard: []
  startOver: []
  dismissError: []
}>()

const EXAMPLE_INDEXES = [0, 1, 2]

const { t } = useI18n()
const { canEdit } = useTripAccess()

const titleId = useId()
const draft = ref('')
const lastSent = ref('')
const thread = ref<HTMLElement | null>(null)
const input = ref<HTMLTextAreaElement | null>(null)

const isNewTrip = computed(() => props.tripStart === null)
const examples = computed(() => {
  const group = isNewTrip.value ? 'newTrip' : 'trip'
  return EXAMPLE_INDEXES.map((index) => t(`planner.examples.${group}.${index}`))
})
const start = computed(() => props.tripStart ?? props.proposedTrip?.startDate ?? '')
const ordered = computed(() =>
  sortedChanges(props.changes).map((change) => ({
    change,
    view: planChangeView(change, start.value),
  })),
)
const hasProposal = computed(() => ordered.value.length > 0 || props.proposedTrip !== null)
const applyLabel = computed(() => {
  if (props.applying) {
    return isNewTrip.value ? t('planner.creating') : t('planner.applying')
  }

  return isNewTrip.value
    ? t('planner.createTrip')
    : t('planner.applyChanges', { changes: changesLabel(ordered.value.length) })
})
const canSend = computed(() => draft.value.trim() !== '' && !props.sending)

async function scrollToEnd() {
  await nextTick()
  if (thread.value) {
    thread.value.scrollTop = thread.value.scrollHeight
  }
}

watch(() => [props.messages.length, props.changes.length, props.sending], scrollToEnd)

watch(
  () => props.open,
  async (open) => {
    if (open) {
      await scrollToEnd()
      input.value?.focus()
    }
  },
)

function submit() {
  if (!canSend.value) {
    return
  }

  lastSent.value = draft.value.trim()
  emit('send', lastSent.value)
  draft.value = ''
}

watch(
  () => props.sending,
  (sending, wasSending) => {
    if (wasSending && !sending && props.error && draft.value === '') {
      draft.value = lastSent.value
    }
  },
)

function onKeydown(event: KeyboardEvent) {
  if (event.key === 'Enter' && !event.shiftKey && !event.isComposing) {
    event.preventDefault()
    submit()
  }
}

function onPanelKeydown(event: KeyboardEvent) {
  if (event.key === 'Escape') {
    event.stopPropagation()
    emit('close')
  }
}

function useExample(example: string) {
  draft.value = example
  input.value?.focus()
}

const SWIPE_TO_CLOSE = 60
let swipeStartY: number | null = null

function startSwipe(event: TouchEvent) {
  swipeStartY = event.touches[0]?.clientY ?? null
}

function endSwipe(event: TouchEvent) {
  const endY = event.changedTouches[0]?.clientY
  if (swipeStartY !== null && endY !== undefined && endY - swipeStartY > SWIPE_TO_CLOSE) {
    emit('close')
  }
  swipeStartY = null
}
</script>

<template>
  <Transition name="backdrop">
    <div
      v-if="open"
      class="planner-backdrop"
      data-testid="planner-backdrop"
      @click="emit('close')"
    />
  </Transition>
  <Transition name="widget">
    <section
      v-if="open"
      class="planner-widget"
      role="dialog"
      aria-modal="false"
      :aria-labelledby="titleId"
      data-testid="planner-panel"
      @keydown="onPanelKeydown"
    >
      <div
        class="sheet-handle"
        aria-hidden="true"
        @touchstart.passive="startSwipe"
        @touchend="endSwipe"
      ></div>
      <header class="planner-header" @touchstart.passive="startSwipe" @touchend="endSwipe">
        <div>
          <span class="eyebrow">{{ t('planner.eyebrow') }}</span>
          <h2 :id="titleId" class="section-title">{{ t('planner.title') }}</h2>
        </div>
        <div class="header-actions">
          <button
            v-if="messages.length > 0"
            type="button"
            class="btn btn-ghost btn-small"
            data-testid="planner-start-over"
            :disabled="sending || applying"
            @click="emit('startOver')"
          >
            {{ t('planner.startOver') }}
          </button>
          <button
            type="button"
            class="btn btn-ghost btn-small"
            :aria-label="t('planner.close')"
            data-testid="close-planner"
            @click="emit('close')"
          >
            ✕
          </button>
        </div>
      </header>

      <div ref="thread" class="thread" data-testid="planner-thread">
        <div v-if="messages.length === 0" class="intro" data-testid="planner-intro">
          <I18nT v-if="isNewTrip" keypath="planner.intro.newTrip" tag="p" scope="global">
            <template #action>
              <strong>{{ t('planner.createTrip') }}</strong>
            </template>
          </I18nT>
          <I18nT v-else keypath="planner.intro.trip" tag="p" scope="global">
            <template #action>
              <strong>{{ t('planner.apply') }}</strong>
            </template>
          </I18nT>
          <div class="examples">
            <button
              v-for="example in examples"
              :key="example"
              type="button"
              class="example"
              data-testid="planner-example"
              @click="useExample(example)"
            >
              {{ example }}
            </button>
          </div>
        </div>

        <p
          v-for="(message, index) in messages"
          :key="index"
          class="bubble"
          :class="message.role === 'User' ? 'from-user' : 'from-planner'"
          data-testid="planner-message"
          :data-role="message.role"
        >
          {{ message.text }}
        </p>

        <p v-if="sending" class="bubble from-planner thinking" data-testid="planner-thinking">
          <span class="dot" /><span class="dot" /><span class="dot" />
          <span class="visually-hidden">{{ t('planner.thinking') }}</span>
        </p>

        <section
          v-if="hasProposal"
          class="proposal"
          :aria-label="t('planner.proposal')"
          data-testid="planner-proposal"
        >
          <div v-if="proposedTrip" class="proposed-trip" data-testid="planner-trip">
            <span class="trip-icon" aria-hidden="true">🧳</span>
            <span class="change-text">
              <span class="change-title">{{ proposedTrip.name }}</span>
              <span class="change-detail">{{ planTripSummary(proposedTrip) }}</span>
            </span>
          </div>
          <h3 v-if="ordered.length > 0" class="proposal-title">
            {{ isNewTrip ? t('planner.activities') : t('planner.proposedChanges') }}
            <span class="chip">{{ ordered.length }}</span>
          </h3>
          <ul v-if="ordered.length > 0" class="changes">
            <li
              v-for="{ change, view } in ordered"
              :key="`${change.kind}-${change.ref}`"
              class="change"
              :class="`kind-${change.kind.toLowerCase()}`"
              data-testid="planner-change"
            >
              <span class="change-icon" aria-hidden="true">{{ view.icon }}</span>
              <span class="change-text">
                <span class="change-title">
                  <span class="visually-hidden">{{ `${view.verb} ` }}</span
                  >{{ view.title }}
                </span>
                <span class="change-detail">{{ view.detail }}</span>
                <span v-if="change.place" class="change-place">{{ change.place.address }}</span>
              </span>
            </li>
          </ul>
          <div class="proposal-actions">
            <button
              type="button"
              class="btn btn-secondary"
              data-testid="planner-discard"
              :disabled="applying"
              @click="emit('discard')"
            >
              {{ t('planner.discard') }}
            </button>
            <button
              v-if="canEdit"
              type="button"
              class="btn btn-primary"
              data-testid="planner-apply"
              :disabled="applying || sending"
              @click="emit('apply')"
            >
              {{ applyLabel }}
            </button>
          </div>
          <p v-if="!canEdit" class="view-only-note" data-testid="planner-view-only">
            {{ t('sharing.plannerViewOnly') }}
          </p>
        </section>
      </div>

      <div v-if="error" role="alert" class="alert planner-error" data-testid="planner-error">
        <span>{{ error }}</span>
        <button
          type="button"
          class="alert-close"
          :aria-label="t('planner.dismiss')"
          data-testid="dismiss-planner-error"
          @click="emit('dismissError')"
        >
          ✕
        </button>
      </div>

      <form class="composer" data-testid="planner-form" @submit.prevent="submit">
        <textarea
          ref="input"
          v-model="draft"
          class="text-input composer-input"
          name="plannerMessage"
          rows="2"
          :maxlength="MAX_PLANNER_MESSAGE_LENGTH"
          :placeholder="
            isNewTrip ? t('planner.placeholder.newTrip') : t('planner.placeholder.trip')
          "
          :aria-label="t('planner.messageLabel')"
          @keydown="onKeydown"
        />
        <button
          type="submit"
          class="btn btn-primary send"
          data-testid="planner-send"
          :disabled="!canSend"
          :aria-label="t('planner.send')"
        >
          ↑
        </button>
      </form>
    </section>
  </Transition>
</template>

<style scoped>
.planner-backdrop,
.sheet-handle {
  display: none;
}

.planner-widget {
  position: fixed;
  right: 1.5rem;
  bottom: calc(5.5rem + env(safe-area-inset-bottom));
  z-index: 80;
  display: flex;
  flex-direction: column;
  width: min(400px, calc(100vw - 3rem));
  height: min(620px, calc(100vh - 8rem));
  overflow: hidden;
  background: var(--color-surface);
  border: 1px solid var(--color-border);
  border-radius: var(--radius-lg);
  box-shadow: 0 24px 60px -20px rgb(22 30 40 / 0.45);
  transform-origin: bottom right;
}

.widget-enter-active,
.widget-leave-active {
  transition:
    opacity 0.18s ease,
    transform 0.18s ease;
}

.widget-enter-from,
.widget-leave-to {
  opacity: 0;
  transform: translateY(12px) scale(0.97);
}

.planner-header {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 1rem;
  padding: 1rem 1.1rem 0.75rem;
  border-bottom: 1px solid var(--color-border);
}

.header-actions {
  display: flex;
  gap: 0.25rem;
}

.thread {
  flex: 1;
  min-height: 0;
  display: flex;
  flex-direction: column;
  gap: 0.6rem;
  padding: 1rem 1.1rem;
  overflow-y: auto;
}

.intro {
  display: flex;
  flex-direction: column;
  gap: 0.8rem;
  font-size: 0.92rem;
  color: var(--color-muted);
}

.examples {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: 0.4rem;
}

.example {
  padding: 0.4rem 0.8rem;
  font: inherit;
  font-size: 0.85rem;
  text-align: left;
  color: var(--color-primary);
  background: var(--color-primary-soft);
  border: 1px solid transparent;
  border-radius: 999px;
  cursor: pointer;
}

.example:hover {
  border-color: var(--color-primary);
}

.bubble {
  max-width: 85%;
  padding: 0.6rem 0.85rem;
  font-size: 0.92rem;
  line-height: 1.45;
  white-space: pre-wrap;
  overflow-wrap: anywhere;
  border-radius: 14px;
}

.from-user {
  align-self: flex-end;
  color: #fff;
  background: var(--color-primary);
  border-bottom-right-radius: 4px;
}

.from-planner {
  align-self: flex-start;
  background: var(--color-surface-muted);
  border: 1px solid var(--color-border);
  border-bottom-left-radius: 4px;
}

.thinking {
  display: flex;
  gap: 0.3rem;
}

.thinking .dot {
  width: 0.45rem;
  height: 0.45rem;
  background: var(--color-subtle);
  border-radius: 50%;
  animation: blink 1.2s infinite ease-in-out;
}

.thinking .dot:nth-child(2) {
  animation-delay: 0.2s;
}

.thinking .dot:nth-child(3) {
  animation-delay: 0.4s;
}

@keyframes blink {
  0%,
  80%,
  100% {
    opacity: 0.25;
  }

  40% {
    opacity: 1;
  }
}

.proposal {
  display: flex;
  flex-direction: column;
  gap: 0.6rem;
  margin-top: 0.4rem;
  padding: 0.9rem;
  background: var(--color-surface);
  border: 1px solid var(--color-border-strong);
  border-radius: var(--radius-md, 12px);
}

.proposed-trip {
  display: flex;
  align-items: flex-start;
  gap: 0.6rem;
  padding-bottom: 0.6rem;
  border-bottom: 1px dashed var(--color-border);
}

.trip-icon {
  flex-shrink: 0;
  display: grid;
  place-items: center;
  width: 1.5rem;
  height: 1.5rem;
  font-size: 0.95rem;
}

.proposal-title {
  display: flex;
  align-items: center;
  gap: 0.4rem;
  font-size: 0.85rem;
  font-weight: 700;
  letter-spacing: 0.02em;
}

.changes {
  display: flex;
  flex-direction: column;
  gap: 0.35rem;
  margin: 0;
  padding: 0;
  list-style: none;
}

.change {
  display: flex;
  align-items: flex-start;
  gap: 0.6rem;
}

.change-icon {
  flex-shrink: 0;
  display: grid;
  place-items: center;
  width: 1.5rem;
  height: 1.5rem;
  font-weight: 700;
  color: var(--color-primary);
  background: var(--color-primary-soft);
  border-radius: 50%;
}

.kind-remove .change-icon {
  color: var(--color-danger);
  background: var(--color-danger-soft);
}

.kind-move .change-icon {
  color: var(--color-accent);
  background: var(--color-accent-soft);
}

.change-text {
  display: flex;
  flex-direction: column;
  min-width: 0;
}

.change-title {
  font-size: 0.9rem;
  font-weight: 600;
}

.kind-remove .change-title {
  text-decoration: line-through;
  color: var(--color-muted);
}

.change-detail {
  font-size: 0.8rem;
  font-variant-numeric: tabular-nums;
  color: var(--color-muted);
}

.change-place {
  overflow: hidden;
  font-size: 0.76rem;
  color: var(--color-subtle);
  text-overflow: ellipsis;
  white-space: nowrap;
}

.proposal-actions {
  display: flex;
  gap: 0.5rem;
}

.proposal-actions .btn {
  flex: 1;
}

.view-only-note {
  font-size: 0.82rem;
  color: var(--color-muted);
}

.planner-error {
  margin: 0 1.1rem 0.5rem;
}

.composer {
  display: flex;
  align-items: flex-end;
  gap: 0.5rem;
  padding: 0.75rem 1.1rem calc(0.9rem + env(safe-area-inset-bottom));
  border-top: 1px solid var(--color-border);
}

.composer-input {
  flex: 1;
  height: auto;
  min-height: 2.75rem;
  max-height: 8rem;
  padding: 0.6rem 0.9rem;
  line-height: 1.4;
  resize: none;
}

.send {
  width: 2.75rem;
  height: 2.75rem;
  padding: 0;
  font-size: 1.1rem;
}

.visually-hidden {
  position: absolute;
  width: 1px;
  height: 1px;
  overflow: hidden;
  clip: rect(0 0 0 0);
  white-space: nowrap;
}

@media (max-width: 720px) {
  .planner-backdrop {
    position: fixed;
    inset: 0;
    z-index: 79;
    display: block;
    background: rgb(22 30 40 / 0.32);
  }

  .backdrop-enter-active,
  .backdrop-leave-active {
    transition: opacity 0.18s ease;
  }

  .backdrop-enter-from,
  .backdrop-leave-to {
    opacity: 0;
  }

  .planner-widget {
    inset: auto 0 0;
    width: auto;
    height: auto;
    min-height: min(55dvh, 460px);
    max-height: 85dvh;
    padding-bottom: env(safe-area-inset-bottom);
    border-radius: var(--radius-lg) var(--radius-lg) 0 0;
    border-bottom: 0;
    transform-origin: bottom center;
  }

  .sheet-handle {
    display: block;
    flex-shrink: 0;
    width: 2.5rem;
    height: 0.3rem;
    margin: 0.55rem auto 0;
    background: var(--color-border-strong, rgb(27 36 49 / 0.18));
    border-radius: 999px;
  }

  .widget-enter-from,
  .widget-leave-to {
    transform: translateY(40px);
  }
}
</style>
