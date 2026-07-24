<script setup>
import { ref } from 'vue'
import {
  assignHomeworkToGroup,
  unassignHomeworkFromGroup,
  updateGroupHomeworkDueDate,
} from '../../api/homeworkApi'
import { formatDateTime } from '../../utils/formatters'

const props = defineProps({
  homeworkItems: {
    type: Array,
    default: () => [],
  },
  groups: {
    type: Array,
    default: () => [],
  },
  loading: {
    type: Boolean,
    default: false,
  },
  saving: {
    type: Boolean,
    default: false,
  },
  error: {
    type: String,
    default: '',
  },
})

const emit = defineEmits([
  'create-homework',
  'edit-homework',
  'delete-homework',
  'reload',
])

const openedAssignmentId = ref('')
const dueDateDrafts = ref({})
const assigningKey = ref('')
const localError = ref('')

function getAssignedGroup(item, groupId) {
  return (item.assignedGroups || []).find((assignedGroup) =>
    Number(assignedGroup.groupId) === Number(groupId)
  )
}

function toDatetimeLocal(value) {
  if (!value) return ''

  const date = new Date(value)
  const offset = date.getTimezoneOffset() * 60000
  return new Date(date.getTime() - offset).toISOString().slice(0, 16)
}

function getDraftKey(homeworkId, groupId) {
  return `${homeworkId}-${groupId}`
}

function ensureDraft(item, group) {
  const key = getDraftKey(item.id, group.id)

  if (dueDateDrafts.value[key] === undefined) {
    dueDateDrafts.value[key] = toDatetimeLocal(getAssignedGroup(item, group.id)?.dueDate)
  }

  return key
}

function getDraftIso(item, group) {
  const value = dueDateDrafts.value[ensureDraft(item, group)]
  return value ? new Date(value).toISOString() : null
}

function toggleAssignPanel(item) {
  localError.value = ''
  openedAssignmentId.value = String(openedAssignmentId.value) === String(item.id) ? '' : String(item.id)

  if (String(openedAssignmentId.value) === String(item.id)) {
    props.groups.forEach((group) => ensureDraft(item, group))
  }
}

async function assignToGroup(item, group) {
  const key = getDraftKey(item.id, group.id)

  if (!dueDateDrafts.value[key]) {
    localError.value = 'Укажите срок сдачи.'
    return
  }

  assigningKey.value = `assign-${key}`
  localError.value = ''

  try {
    await assignHomeworkToGroup({
      groupId: Number(group.id),
      homeworkAssignmentId: Number(item.id),
      dueDate: getDraftIso(item, group),
    })
    emit('reload')
  } catch (err) {
    localError.value = err.message || 'Не удалось назначить домашнее задание группе.'
  } finally {
    assigningKey.value = ''
  }
}

async function updateDueDate(item, group, assignedGroup) {
  const key = getDraftKey(item.id, group.id)
  assigningKey.value = `due-${key}`
  localError.value = ''

  try {
    await updateGroupHomeworkDueDate(assignedGroup.groupHomeworkAssignmentId, {
      dueDate: getDraftIso(item, group),
    })
    emit('reload')
  } catch (err) {
    localError.value = err.message || 'Не удалось изменить срок сдачи.'
  } finally {
    assigningKey.value = ''
  }
}

async function unassignFromGroup(item, group, assignedGroup) {
  const key = getDraftKey(item.id, group.id)
  assigningKey.value = `unassign-${key}`
  localError.value = ''

  try {
    await unassignHomeworkFromGroup(assignedGroup.groupHomeworkAssignmentId)
    emit('reload')
  } catch (err) {
    localError.value = err.message || 'Не удалось отменить назначение.'
  } finally {
    assigningKey.value = ''
  }
}
</script>

<template>
  <section class="homework-panel">
    <div class="section-heading">
      <div>
        <span class="kicker">Курс</span>
        <h1>Домашние задания</h1>
      </div>
      <button type="button" class="primary-button" @click="emit('create-homework')">
        Создать ДЗ
      </button>
    </div>

    <p v-if="loading" class="muted">Загрузка домашних заданий...</p>
    <p v-if="error || localError" class="error-message">{{ error || localError }}</p>

    <article v-if="!loading && !homeworkItems.length" class="empty-panel">
      <h2>Домашние задания пока не созданы.</h2>
      <button type="button" class="primary-button" @click="emit('create-homework')">
        Создать первое ДЗ
      </button>
    </article>

    <div v-else class="homework-list">
      <article v-for="item in homeworkItems" :key="item.id" class="homework-card">
        <div class="homework-main">
          <div>
            <span class="topic-label">{{ item.topicTitle || 'Тема не указана' }}</span>
            <h2>{{ item.title }}</h2>
          </div>

          <div class="meta-grid">
            <span>{{ item.maxPoints }} баллов</span>
            <span>{{ item.isRequired === false ? 'Необязательное' : 'Обязательное' }}</span>
            <span>{{ item.requiresSubmission ? 'С отправкой' : 'Без отправки' }}</span>
            <span>{{ item.codeLanguage || 'Язык не выбран' }}</span>
            <span>{{ item.assignedGroupsCount || 0 }} групп</span>
          </div>
        </div>

        <div class="actions">
          <button
            type="button"
            class="secondary-button"
            @click="emit('edit-homework', item)"
          >
            Редактировать
          </button>
          <button
            type="button"
            class="secondary-button"
            :disabled="saving"
            @click="emit('delete-homework', item)"
          >
            Удалить
          </button>
          <button
            type="button"
            class="secondary-button"
            @click="toggleAssignPanel(item)"
          >
            Назначить группам
          </button>
        </div>

        <div v-if="String(openedAssignmentId) === String(item.id)" class="assign-panel">
          <p v-if="!groups.length" class="muted">Группы курса пока не созданы.</p>

          <article v-for="group in groups" :key="group.id" class="group-row">
            <div>
              <strong>{{ group.name }}</strong>
              <small v-if="getAssignedGroup(item, group.id)">
                Срок: {{ formatDateTime(getAssignedGroup(item, group.id).dueDate) }}
              </small>
              <small v-else>Не назначено</small>
            </div>

            <label>
              <span>Срок сдачи</span>
              <input
                v-model="dueDateDrafts[ensureDraft(item, group)]"
                type="datetime-local"
              />
            </label>

            <div class="group-actions">
              <button
                v-if="!getAssignedGroup(item, group.id)"
                type="button"
                class="primary-button"
                :disabled="assigningKey === `assign-${getDraftKey(item.id, group.id)}`"
                @click="assignToGroup(item, group)"
              >
                Назначить
              </button>
              <template v-else>
                <button
                  type="button"
                  class="secondary-button"
                  :disabled="assigningKey === `due-${getDraftKey(item.id, group.id)}`"
                  @click="updateDueDate(item, group, getAssignedGroup(item, group.id))"
                >
                  Срок
                </button>
                <button
                  type="button"
                  class="secondary-button danger-text"
                  :disabled="assigningKey === `unassign-${getDraftKey(item.id, group.id)}`"
                  @click="unassignFromGroup(item, group, getAssignedGroup(item, group.id))"
                >
                  Отменить
                </button>
              </template>
            </div>
          </article>
        </div>
      </article>
    </div>
  </section>
</template>

<style scoped>
.homework-panel,
.homework-list,
.homework-main,
.assign-panel {
  display: grid;
  gap: 16px;
}

.homework-panel,
.homework-card,
.empty-panel {
  padding: 18px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
  box-shadow: 0 12px 28px rgba(28, 56, 52, 0.08);
}

.section-heading,
.homework-card,
.actions,
.group-row,
.group-actions {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  flex-wrap: wrap;
}

.homework-card {
  align-items: flex-start;
}

.homework-main {
  min-width: min(520px, 100%);
  flex: 1;
}

.meta-grid {
  display: flex;
  gap: 8px;
  flex-wrap: wrap;
}

.meta-grid span {
  padding: 6px 9px;
  border-radius: 8px;
  background: #f3f7f5;
  color: #51606e;
  font-size: 13px;
  font-weight: 850;
}

.assign-panel {
  width: 100%;
  margin-top: 4px;
  padding-top: 14px;
  border-top: 1px solid #dce6e2;
}

.group-row {
  padding: 12px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #fbfdfc;
}

label {
  display: grid;
  gap: 6px;
}

input {
  min-height: 38px;
  border: 1px solid #cad8d3;
  border-radius: 8px;
  padding: 0 10px;
  color: #172331;
  font: inherit;
}

.kicker,
.muted,
.topic-label,
small,
label span {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

.topic-label {
  color: #2f7c72;
}

h1,
h2,
p {
  margin: 0;
}

h1 {
  color: #172331;
  font-size: 28px;
  font-weight: 950;
}

h2 {
  color: #172331;
  font-size: 18px;
  font-weight: 900;
}

.primary-button,
.secondary-button {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 38px;
  border-radius: 8px;
  padding: 0 12px;
  font: inherit;
  font-weight: 850;
  cursor: pointer;
}

.primary-button {
  border: 0;
  background: #245c55;
  color: #ffffff;
}

.secondary-button {
  border: 1px solid #cad8d3;
  background: #ffffff;
  color: #245c55;
}

.danger-text {
  color: #a33a2f;
}

.error-message {
  margin: 0;
  padding: 10px 12px;
  border-radius: 8px;
  background: #ffe7e4;
  color: #a33a2f;
  font-size: 14px;
  font-weight: 800;
}

button:disabled {
  cursor: not-allowed;
  opacity: 0.6;
}
</style>
