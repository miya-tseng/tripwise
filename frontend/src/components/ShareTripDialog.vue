<script setup lang="ts">
import { computed, onBeforeUnmount, ref, useId, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import {
  changeMemberRole,
  createInvite,
  fetchInvite,
  fetchMembers,
  inviteUrl,
  removeMember,
  turnOffInvite,
} from '@/api/sharing'
import BaseDialog from '@/components/BaseDialog.vue'
import ConfirmDialog from '@/components/ConfirmDialog.vue'
import SelectMenu, { type SelectOption } from '@/components/SelectMenu.vue'
import {
  MEMBER_ROLES,
  type MemberRole,
  type TripInvite,
  type TripMember,
  type TripRole,
} from '@/types/sharing'
import { errorMessage } from '@/utils/errors'

const COPIED_MS = 2000

const props = defineProps<{
  open: boolean
  tripId: string
  tripName: string
  role: TripRole
}>()

const emit = defineEmits<{
  close: []
  left: []
}>()

const { t } = useI18n()
const titleId = useId()

const members = ref<TripMember[]>([])
const invite = ref<TripInvite | null>(null)
const inviteRole = ref<MemberRole>('Viewer')
const loading = ref(false)
const busy = ref(false)
const error = ref<string | null>(null)
const copied = ref(false)
const linkReplaced = ref(false)
const memberToRemove = ref<TripMember | null>(null)
const confirmingLeave = ref(false)
let copiedTimer: ReturnType<typeof setTimeout> | undefined

const isOwner = computed(() => props.role === 'Owner')
const me = computed(() => members.value.find((member) => member.isYou) ?? null)
const link = computed(() => (invite.value ? inviteUrl(invite.value.token) : ''))
const roleOptions = computed<SelectOption[]>(() =>
  MEMBER_ROLES.map((role) => ({ value: role, label: t(`sharing.roles.${role}`) })),
)
const removeMessage = computed(() =>
  memberToRemove.value ? t('sharing.list.removeMessage', { name: memberToRemove.value.name }) : '',
)

function initialOf(member: TripMember): string {
  return member.name.trim().charAt(0).toUpperCase() || '?'
}

async function run(action: () => Promise<void>): Promise<boolean> {
  busy.value = true
  error.value = null

  try {
    await action()
    return true
  } catch (e) {
    error.value = errorMessage(e)
    return false
  } finally {
    busy.value = false
  }
}

async function load() {
  loading.value = true
  error.value = null
  linkReplaced.value = false
  copied.value = false

  try {
    const [loadedMembers, loadedInvite] = await Promise.all([
      fetchMembers(props.tripId),
      isOwner.value ? fetchInvite(props.tripId) : Promise.resolve(null),
    ])
    members.value = loadedMembers
    invite.value = loadedInvite
    inviteRole.value = loadedInvite?.role ?? 'Viewer'
  } catch (e) {
    error.value = errorMessage(e)
  } finally {
    loading.value = false
  }
}

watch(
  () => props.open,
  (open) => {
    if (open) {
      void load()
    }
  },
  { immediate: true },
)

onBeforeUnmount(() => clearTimeout(copiedTimer))

async function makeLink(role: MemberRole) {
  const hadLink = invite.value !== null
  const made = await run(async () => {
    invite.value = await createInvite(props.tripId, role)
  })

  if (made) {
    copied.value = false
    linkReplaced.value = hadLink
  }
}

function chooseInviteRole(value: string) {
  const role = value as MemberRole

  if (role === inviteRole.value) {
    return
  }

  inviteRole.value = role

  if (invite.value) {
    void makeLink(role)
  }
}

async function copyLink() {
  try {
    await navigator.clipboard.writeText(link.value)
    copied.value = true
    clearTimeout(copiedTimer)
    copiedTimer = setTimeout(() => (copied.value = false), COPIED_MS)
  } catch {
    copied.value = false
  }
}

async function turnOff() {
  const done = await run(() => turnOffInvite(props.tripId))

  if (done) {
    invite.value = null
    linkReplaced.value = false
  }
}

async function changeRole(member: TripMember, value: string) {
  const role = value as MemberRole

  if (role === member.role) {
    return
  }

  const changed = await run(() => changeMemberRole(props.tripId, member.userId, role))

  if (changed) {
    members.value = members.value.map((item) =>
      item.userId === member.userId ? { ...item, role } : item,
    )
  }
}

async function confirmRemove() {
  const member = memberToRemove.value
  memberToRemove.value = null

  if (!member) {
    return
  }

  const removed = await run(() => removeMember(props.tripId, member.userId))

  if (removed) {
    members.value = members.value.filter((item) => item.userId !== member.userId)
  }
}

async function confirmLeave() {
  confirmingLeave.value = false
  const self = me.value

  if (!self) {
    return
  }

  const left = await run(() => removeMember(props.tripId, self.userId))

  if (left) {
    emit('left')
  }
}
</script>

<template>
  <BaseDialog
    :open="open"
    :labelledby="titleId"
    variant="sheet"
    width="520px"
    testid="share-dialog"
    @close="emit('close')"
  >
    <header class="head">
      <div class="head-text">
        <span class="eyebrow">{{ tripName }}</span>
        <h2 :id="titleId" class="title">
          {{ isOwner ? t('sharing.shareTitle') : t('sharing.membersTitle') }}
        </h2>
      </div>
      <button
        type="button"
        class="btn btn-ghost btn-small close"
        :aria-label="t('sharing.close')"
        data-testid="close-share-dialog"
        @click="emit('close')"
      >
        ✕
      </button>
    </header>

    <div class="body">
      <div v-if="error" role="alert" class="alert" data-testid="share-error">
        <span>{{ error }}</span>
        <button
          type="button"
          class="alert-close"
          :aria-label="t('ui.dismiss')"
          @click="error = null"
        >
          ✕
        </button>
      </div>

      <p v-if="loading" class="muted">{{ t('sharing.loading') }}</p>

      <template v-else>
        <section v-if="isOwner" class="block invite" data-testid="invite-section">
          <h3 class="block-title">{{ t('sharing.invite.title') }}</h3>
          <p class="muted small">{{ t('sharing.invite.hint') }}</p>

          <div class="invite-role">
            <span class="field-label">{{ t('sharing.invite.role') }}</span>
            <SelectMenu
              :model-value="inviteRole"
              :options="roleOptions"
              :label="t('sharing.invite.role')"
              data-testid="invite-role"
              @update:model-value="chooseInviteRole"
            />
          </div>

          <template v-if="invite">
            <div class="link-row">
              <input
                class="text-input link-input"
                type="text"
                readonly
                :value="link"
                :aria-label="t('sharing.invite.url')"
                data-testid="invite-url"
                @focus="($event.target as HTMLInputElement).select()"
              />
              <button
                type="button"
                class="btn btn-primary"
                data-testid="copy-invite"
                @click="copyLink"
              >
                {{ copied ? t('sharing.invite.copied') : t('sharing.invite.copy') }}
              </button>
            </div>
            <p v-if="copied" class="sr-status" role="status" data-testid="invite-copied">
              {{ t('sharing.invite.copied') }}
            </p>
            <p v-if="linkReplaced" class="muted small" role="status" data-testid="invite-replaced">
              {{ t('sharing.invite.roleChanged') }}
            </p>
            <button
              type="button"
              class="btn btn-ghost btn-small turn-off"
              :disabled="busy"
              data-testid="turn-off-invite"
              @click="turnOff"
            >
              {{ t('sharing.invite.turnOff') }}
            </button>
          </template>
          <button
            v-else
            type="button"
            class="btn btn-primary"
            :disabled="busy"
            data-testid="create-invite"
            @click="makeLink(inviteRole)"
          >
            {{ busy ? t('sharing.invite.creating') : t('sharing.invite.create') }}
          </button>
        </section>

        <section class="block" data-testid="members-section">
          <h3 class="block-title">{{ t('sharing.list.title') }}</h3>
          <ul class="members">
            <li v-for="member in members" :key="member.userId" class="member" data-testid="member">
              <span class="avatar" aria-hidden="true">{{ initialOf(member) }}</span>
              <span class="member-text">
                <span class="member-name" data-testid="member-name">
                  {{ member.name }}
                  <span v-if="member.isYou" class="you" data-testid="member-you">{{
                    t('sharing.list.you')
                  }}</span>
                </span>
                <span class="member-email">{{ member.email }}</span>
              </span>
              <template v-if="isOwner && member.role !== 'Owner'">
                <SelectMenu
                  class="member-role-select"
                  :model-value="member.role"
                  :options="roleOptions"
                  :label="t('sharing.list.roleOf', { name: member.name })"
                  align="end"
                  data-testid="member-role-select"
                  @update:model-value="(value) => changeRole(member, value)"
                />
                <button
                  type="button"
                  class="btn btn-ghost btn-small remove"
                  :aria-label="t('sharing.list.removeLabel', { name: member.name })"
                  :disabled="busy"
                  data-testid="remove-member"
                  @click="memberToRemove = member"
                >
                  {{ t('sharing.list.remove') }}
                </button>
              </template>
              <span v-else class="chip role-chip" data-testid="member-role">
                {{ t(`sharing.roles.${member.role}`) }}
              </span>
            </li>
          </ul>
        </section>

        <button
          v-if="!isOwner && me"
          type="button"
          class="btn btn-danger-outline leave"
          :disabled="busy"
          data-testid="leave-trip"
          @click="confirmingLeave = true"
        >
          {{ t('sharing.leave.button') }}
        </button>
      </template>
    </div>
  </BaseDialog>

  <ConfirmDialog
    :open="memberToRemove !== null"
    :title="t('sharing.list.removeTitle')"
    :message="removeMessage"
    :confirm-label="t('sharing.list.remove')"
    @confirm="confirmRemove"
    @cancel="memberToRemove = null"
  />
  <ConfirmDialog
    :open="confirmingLeave"
    :title="t('sharing.leave.title')"
    :message="t('sharing.leave.message', { name: tripName })"
    :confirm-label="t('sharing.leave.button')"
    @confirm="confirmLeave"
    @cancel="confirmingLeave = false"
  />
</template>

<style scoped>
.head {
  display: flex;
  align-items: flex-start;
  gap: 1rem;
  padding: 1.4rem 1.5rem 0.9rem;
  border-bottom: 1px solid var(--color-border);
}

.head-text {
  flex: 1;
  min-width: 0;
}

.head-text .eyebrow {
  display: block;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.title {
  font-family: var(--font-display);
  font-size: 1.35rem;
  line-height: 1.2;
}

.close {
  width: 2.1rem;
  padding: 0;
}

.body {
  display: flex;
  flex-direction: column;
  gap: 1.25rem;
  padding: 1.1rem 1.5rem 1.5rem;
  overflow-y: auto;
}

.block {
  display: flex;
  flex-direction: column;
  gap: 0.6rem;
}

.invite {
  padding: 1rem;
  background: var(--color-surface-muted);
  border: 1px solid var(--color-border);
  border-radius: var(--radius);
}

.block-title {
  font-size: 0.95rem;
  font-weight: 700;
}

.muted {
  color: var(--color-muted);
}

.small {
  font-size: 0.85rem;
}

.invite-role {
  display: grid;
  grid-template-columns: auto minmax(0, 11rem);
  align-items: center;
  gap: 0.75rem;
}

.link-row {
  display: flex;
  gap: 0.5rem;
}

.link-input {
  flex: 1;
  min-width: 0;
  font-size: 0.85rem;
  color: var(--color-muted);
}

.turn-off {
  align-self: flex-start;
  color: var(--color-danger);
}

.sr-status {
  position: absolute;
  width: 1px;
  height: 1px;
  overflow: hidden;
  clip-path: inset(50%);
  white-space: nowrap;
}

.members {
  display: flex;
  flex-direction: column;
  margin: 0;
  padding: 0;
  list-style: none;
}

.member {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  padding: 0.6rem 0;
  border-top: 1px solid var(--color-border);
}

.member:first-child {
  border-top: 0;
}

.avatar {
  flex-shrink: 0;
  display: grid;
  place-items: center;
  width: 2.2rem;
  height: 2.2rem;
  font-size: 0.9rem;
  font-weight: 700;
  color: var(--color-primary);
  background: var(--color-primary-soft);
  border-radius: 50%;
}

.member-text {
  flex: 1;
  display: flex;
  flex-direction: column;
  min-width: 0;
}

.member-name {
  overflow: hidden;
  font-weight: 600;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.you {
  font-weight: 500;
  color: var(--color-muted);
}

.member-email {
  overflow: hidden;
  font-size: 0.82rem;
  color: var(--color-muted);
  text-overflow: ellipsis;
  white-space: nowrap;
}

.member-role-select {
  flex-shrink: 0;
  width: 8.5rem;
}

.member-role-select :deep(.select-trigger) {
  height: 2.1rem;
  font-size: 0.85rem;
}

.remove {
  color: var(--color-danger);
}

.role-chip {
  flex-shrink: 0;
}

.leave {
  align-self: flex-start;
}

@media (max-width: 560px) {
  .member {
    flex-wrap: wrap;
  }

  .member-role-select {
    margin-left: 2.95rem;
  }

  .link-row {
    flex-direction: column;
  }
}
</style>
